using ObjetMetier.Synchronisation;
using System;
using System.Collections.Generic;
using System.Collections.Concurrent;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using ObjetMetier;
using IGestionMetier;

namespace GestionMetier
{
    public class SynchronisationServicePortail : ISynchronisationServicePortail
    {
        private readonly IOptions<Settings> _settings;
        private readonly ILogger<SynchronisationServicePortail> _logger;
        private readonly ISynchroniserEngine _synchroniserEngine;

        // Thread-safe lock registry for active synchronizations
        private static readonly ConcurrentDictionary<string, byte> _activeLocks = new ConcurrentDictionary<string, byte>();

        private static readonly HashSet<string> _supportedModules = new HashSet<string>
        {
            "UTL", "ABN", "HREL", "HFACT", "HRECLAM", "IMPY", "ENC", "RECLAM", "NOTIF", "PDL", "DEVIS"
        };

        public SynchronisationServicePortail(
            IOptions<Settings> settings, 
            ILogger<SynchronisationServicePortail> logger,
            ISynchroniserEngine synchroniserEngine)
        {
            _settings = settings;
            _logger = logger;
            _synchroniserEngine = synchroniserEngine;
        }

        private bool TryLock(string module)
        {
            if (_activeLocks.ContainsKey("GLOBAL"))
                return false;

            return _activeLocks.TryAdd(module, 0);
        }

        private void Unlock(string module)
        {
            _activeLocks.TryRemove(module, out _);
        }

        private bool TryLockGlobal(IEnumerable<string> activeModules)
        {
            if (!_activeLocks.TryAdd("GLOBAL", 0))
                return false;

            foreach (var mod in activeModules)
            {
                if (_activeLocks.ContainsKey(mod))
                {
                    _activeLocks.TryRemove("GLOBAL", out _);
                    return false;
                }
            }
            return true;
        }

        private void UnlockGlobal()
        {
            _activeLocks.TryRemove("GLOBAL", out _);
        }

        public async Task<SynchronisationRunResult> RunModuleAsync(string nomObjet, Administrateur administrateur, string userLogin = null)
        {
            if (nomObjet == "NOTIF" || !_supportedModules.Contains(nomObjet))
            {
                throw new ArgumentException("Le module de synchronisation demandé n'est pas pris en charge.", nameof(nomObjet));
            }

            if (!TryLock(nomObjet))
            {
                throw new InvalidOperationException("Une synchronisation de ce domaine est déjà en cours.");
            }

            try
            {
                return await RunModuleInnerAsync(nomObjet, administrateur, userLogin);
            }
            finally
            {
                Unlock(nomObjet);
            }
        }

        public async Task<IReadOnlyList<SynchronisationRunResult>> RunModulesAsync(IEnumerable<string> modules, Administrateur administrateur, string userLogin = null)
        {
            var results = new List<SynchronisationRunResult>();
            var modulesList = modules.ToList();

            foreach (var mod in modulesList)
            {
                if (mod == "NOTIF" || !_supportedModules.Contains(mod))
                {
                    throw new ArgumentException($"Le module de synchronisation '{mod}' n'est pas pris en charge.", nameof(modules));
                }
            }

            if (!TryLockGlobal(_supportedModules))
            {
                throw new InvalidOperationException("Une synchronisation est déjà en cours.");
            }

            try
            {
                foreach (var mod in modulesList)
                {
                    var result = await RunModuleInnerAsync(mod, administrateur, userLogin);
                    results.Add(result);
                }
            }
            finally
            {
                UnlockGlobal();
            }

            return results;
        }

        public async Task<IReadOnlyList<SynchronisationRunResult>> RunAllAsync(Administrateur administrateur)
        {
            var repo = new MongoRepository(_settings);
            var tsRepo = new GestionTypeSynchronisation(repo);
            var activeTs = tsRepo.ListAllActif();

            var modules = activeTs
                .Select(t => t.NomObjet)
                .Where(m => m != "NOTIF" && _supportedModules.Contains(m))
                .ToList();

            if (!TryLockGlobal(_supportedModules))
            {
                throw new InvalidOperationException("Une synchronisation est déjà en cours.");
            }

            var results = new List<SynchronisationRunResult>();
            try
            {
                foreach (var mod in modules)
                {
                    var result = await RunModuleInnerAsync(mod, administrateur);
                    results.Add(result);
                }
            }
            finally
            {
                UnlockGlobal();
            }

            return results;
        }

        private async Task<SynchronisationRunResult> RunModuleInnerAsync(string nomObjet, Administrateur administrateur, string userLogin = null)
        {
            if (administrateur == null || string.IsNullOrWhiteSpace(administrateur.Login))
            {
                throw new InvalidOperationException("Authenticated administrator information is missing.");
            }

            var startTime = DateTime.Now;
            var newHisto = new HistoSynchronisation
            {
                NomObjet = nomObjet,
                Type = "MANUAL",
                Etat = "0", // RUNNING
                DateDebut = startTime.ToUniversalTime(),
                EstDernier = "0",
                Administrateur = administrateur.Login
            };

            var repo = new MongoRepository(_settings);
            var tsRepo = new GestionTypeSynchronisation(repo);
            var histoRepo = new GestionHistoSynchronisation(repo);

            histoRepo.Create(newHisto);

            var tsList = tsRepo.ListAll();
            var tsInfo = tsList.FirstOrDefault(t => t.NomObjet == nomObjet);
            string libelle = tsInfo?.Libelle ?? nomObjet;

            try
            {
                var initSynchro = new InitSynchro
                {
                    Administrateur = administrateur,
                    Utilisateur = !string.IsNullOrEmpty(userLogin) ? new Utilisateur { Login = userLogin } : null,
                    ListSynchronisationObject = new List<SynchronisationObject>()
                };

                if (initSynchro?.Administrateur == null ||
                    string.IsNullOrWhiteSpace(initSynchro.Administrateur.Login))
                {
                    throw new InvalidOperationException("Authenticated administrator information is missing.");
                }

                // Execute using interface dispatch to prevent circular dependencies
                var syncResult = await Task.Run(() => _synchroniserEngine.SynchronisationTotal(nomObjet, initSynchro, newHisto.Id.ToString()));

                var endTime = DateTime.Now;
                newHisto.NombreElements = syncResult.ProcessedCount;
                newHisto.Etat = "1"; // SUCCESS
                newHisto.Message = "Synchronisation terminée avec succès.";
                histoRepo.UpdateDernierHistoSynch(newHisto);

                // Add admin trace
                try
                {
                    var traceRepo = new GestionAdminTrace<TypeSynchronisation>(repo);
                    var trace = new AdminTrace
                    {
                        Admin = administrateur.Login,
                        DateAction = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                        Domaine = nomObjet,
                        IdAction = "ForcerSynchro",
                        LibelleAction = "ForcerSynchro",
                        Message = $"Synchronisation manuelle réussie pour le module {nomObjet}" + (string.IsNullOrEmpty(userLogin) ? "" : $" (Utilisateur: {userLogin})")
                    };
                    traceRepo.Insert(trace, null, null);
                }
                catch { }

                return new SynchronisationRunResult
                {
                    NomObjet = nomObjet,
                    Libelle = libelle,
                    Success = true,
                    Status = "SUCCESS",
                    ProcessedCount = syncResult.ProcessedCount,
                    StartedAt = startTime,
                    FinishedAt = endTime,
                    DurationMs = (long)(endTime - startTime).TotalMilliseconds,
                    Message = "Synchronisation terminée avec succès.",
                    Details = syncResult.Details
                };
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Erreur lors de la synchronisation manuelle du module {nomObjet}");

                var endTime = DateTime.Now;
                newHisto.Etat = "2"; // FAILED
                newHisto.Erreur = ex.Message;
                newHisto.Message = "La synchronisation a échoué.";
                histoRepo.UpdateDernierHistoSynch(newHisto);

                try
                {
                    var traceRepo = new GestionAdminTrace<TypeSynchronisation>(repo);
                    var trace = new AdminTrace
                    {
                        Admin = administrateur.Login,
                        DateAction = DateTime.Now.ToString("dd/MM/yyyy HH:mm:ss"),
                        Domaine = nomObjet,
                        IdAction = "ForcerSynchro",
                        LibelleAction = "ForcerSynchro",
                        Message = $"Échec de la synchronisation manuelle pour le module {nomObjet}: {ex.Message}"
                    };
                    traceRepo.Insert(trace, null, null);
                }
                catch { }

                return new SynchronisationRunResult
                {
                    NomObjet = nomObjet,
                    Libelle = libelle,
                    Success = false,
                    Status = "FAILED",
                    ProcessedCount = 0,
                    StartedAt = startTime,
                    FinishedAt = endTime,
                    DurationMs = (long)(endTime - startTime).TotalMilliseconds,
                    Message = "La synchronisation a échoué.",
                    Details = new { error = ex.Message, stackTrace = ex.StackTrace }
                };
            }
        }
    }
}
