using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using System.Globalization;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.Synchronisation;
using GestionMetier;
using IGestionMetier;
using AdminWebApi.Contracts.Responses;

namespace AdminWebApi.Controllers
{
    [Produces("application/json")]
    [Route("api/synchronisation")]
    [Authorize]
    public class SynchronisationController : ControllerBase
    {
        private readonly ISynchronisationServicePortail _synchronisationServicePortail;
        private readonly IGestionTypeSynchronisation _gestionTypeSynchronisation;
        private readonly IGestionHistoSynchronisation _gestionHistoSynchronisation;
        private readonly MongoRepository _repository;
        private readonly ILogger<SynchronisationController> _logger;

        private static readonly HashSet<string> _supportedModules = new HashSet<string>
        {
            "UTL", "ABN", "HREL", "HFACT", "HRECLAM", "IMPY", "ENC", "RECLAM", "PDL", "NOTIF", "DEVIS"
        };

        public SynchronisationController(
            ISynchronisationServicePortail synchronisationServicePortail,
            IGestionTypeSynchronisation gestionTypeSynchronisation,
            IGestionHistoSynchronisation gestionHistoSynchronisation,
            IOptions<Settings> settings,
            ILogger<SynchronisationController> logger)
        {
            _synchronisationServicePortail = synchronisationServicePortail;
            _gestionTypeSynchronisation = gestionTypeSynchronisation;
            _gestionHistoSynchronisation = gestionHistoSynchronisation;
            _repository = new MongoRepository(settings);
            _logger = logger;
        }

        private string GetAdminLogin()
        {
            var identity = HttpContext.User.Identity as ClaimsIdentity;
            var claim = identity?.FindFirst(ClaimTypes.NameIdentifier);
            return claim?.Value;
        }

        private async Task<Administrateur> GetCurrentAdminAsync()
        {
            var login = GetAdminLogin();
            if (string.IsNullOrEmpty(login)) return null;

            return await _repository.administrateur
                .Find(a => a.Login == login)
                .FirstOrDefaultAsync();
        }

        [HttpGet, Route("types")]
        public async Task<IActionResult> GetTypes()
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                var list = _gestionTypeSynchronisation.ListAllActif();
                var result = list.Select(ts => new
                {
                    ts.Id,
                    ts.NomObjet,
                    ts.Libelle,
                    ts.Frequence,
                    ts.Heure,
                    ts.Force,
                    Supported = _supportedModules.Contains(ts.NomObjet)
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting synchronization types.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpGet, Route("status")]
        public async Task<IActionResult> GetStatus()
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                var list = _gestionTypeSynchronisation.ListAllActif();
                var statusList = new List<object>();

                foreach (var ts in list)
                {
                    bool isSupported = _supportedModules.Contains(ts.NomObjet);
                    var lastHistory = _gestionHistoSynchronisation.GetLastByNomObjet(ts.NomObjet);

                    string currentState = "IDLE";
                    if (lastHistory != null && lastHistory.Etat == "0")
                    {
                        currentState = "RUNNING";
                    }

                    DateTime? nextExecution = lastHistory?.DatePlanif;
                    DateTime? lastExecution = lastHistory?.DateDebut;
                    
                    string lastResult = null;
                    if (lastHistory != null)
                    {
                        if (lastHistory.Etat == "1") lastResult = "SUCCESS";
                        else if (lastHistory.Etat == "2") lastResult = "FAILED";
                        else if (lastHistory.Etat == "0") lastResult = "RUNNING";
                    }

                    statusList.Add(new
                    {
                        ts.NomObjet,
                        ts.Libelle,
                        Supported = isSupported,
                        Configuration = ts,
                        LastHistory = lastHistory,
                        CurrentState = currentState,
                        NextExecution = nextExecution,
                        LastExecution = lastExecution,
                        LastResult = lastResult
                    });
                }

                return Ok(statusList);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting synchronization status.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpGet, Route("history")]
        public async Task<IActionResult> GetHistory([FromQuery] int page = 1, [FromQuery] int pageSize = 20, [FromQuery] string nomObjet = null)
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                if (page < 1) page = 1;
                if (pageSize < 1) pageSize = 20;

                var filterBuilder = Builders<HistoSynchronisation>.Filter;
                var filter = filterBuilder.Empty;

                if (!string.IsNullOrEmpty(nomObjet))
                {
                    filter = filterBuilder.Eq(x => x.NomObjet, nomObjet);
                }

                var totalItems = await _repository.histoSynchronisations.CountDocumentsAsync(filter);
                var items = await _repository.histoSynchronisations.Find(filter)
                    .SortByDescending(x => x.DateDebut)
                    .Skip((page - 1) * pageSize)
                    .Limit(pageSize)
                    .ToListAsync();

                // Map state codes to string values for front-end clarity
                var mappedItems = items.Select(i => new
                {
                    i.Id,
                    i.NomObjet,
                    i.Type,
                    i.DatePlanif,
                    i.DateDebut,
                    i.DateFin,
                    i.EstDernier,
                    Etat = i.Etat == "1" ? "SUCCESS" : (i.Etat == "2" ? "FAILED" : "RUNNING"),
                    i.NombreElements,
                    i.Message,
                    i.Erreur,
                    i.Administrateur
                });

                return Ok(new
                {
                    Total = totalItems,
                    Items = mappedItems,
                    Page = page,
                    PageSize = pageSize
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting synchronization history.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpPost, Route("run/{nomObjet}")]
        public async Task<IActionResult> RunModule(string nomObjet, [FromBody] RunSyncRequest request = null)
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                if (!_supportedModules.Contains(nomObjet))
                {
                    return BadRequest(new ApiBusinessErrorResponse
                    {
                        Code = "sync_module_unsupported",
                        Message = "Le module de synchronisation demandé n'est pas pris en charge.",
                        MessageFr = "Le module de synchronisation demandé n'est pas pris en charge.",
                        MessageAr = "وحدة المزامنة المطلوبة غير مدعومة."
                    });
                }

                string userLogin = request?.UserLogin;
                var result = await _synchronisationServicePortail.RunModuleAsync(nomObjet, admin, userLogin);
                
                if (!result.Success)
                {
                    return StatusCode(StatusCodes.Status500InternalServerError, result);
                }

                return Ok(result);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(StatusCodes.Status409Conflict, new ApiBusinessErrorResponse
                {
                    Code = "sync_already_running",
                    Message = ex.Message,
                    MessageFr = "Une synchronisation de ce domaine est déjà en cours.",
                    MessageAr = "مزامنة هذا المجال قيد التنفيذ بالفعل."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error running synchronization for module {nomObjet}.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpPost, Route("forcerSynchronisation")]
        public async Task<IActionResult> ForcerSynchronisation([FromBody] string nomObjet)
        {
            return await RunModule(nomObjet, null);
        }

        [HttpPost, Route("run")]
        public async Task<IActionResult> RunModules([FromBody] RunSyncRequest request)
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                if (request == null || request.Modules == null || !request.Modules.Any())
                {
                    return BadRequest(new ApiBusinessErrorResponse
                    {
                        Code = "no_module_selected",
                        Message = "Sélectionnez au moins un domaine.",
                        MessageFr = "Sélectionnez au moins un domaine.",
                        MessageAr = "يرجى تحديد مجال واحد على الأقل."
                    });
                }

                foreach (var mod in request.Modules)
                {
                    if (!_supportedModules.Contains(mod))
                    {
                        return BadRequest(new ApiBusinessErrorResponse
                        {
                            Code = "sync_module_unsupported",
                            Message = $"Le module de synchronisation '{mod}' n'est pas pris en charge.",
                            MessageFr = $"Le module de synchronisation '{mod}' n'est pas pris en charge.",
                            MessageAr = $"وحدة المزامنة '{mod}' غير مدعومة."
                        });
                    }
                }

                var results = await _synchronisationServicePortail.RunModulesAsync(request.Modules, admin, request.UserLogin);
                return Ok(results);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(StatusCodes.Status409Conflict, new ApiBusinessErrorResponse
                {
                    Code = "sync_already_running",
                    Message = ex.Message,
                    MessageFr = "Une synchronisation de ce domaine est déjà en cours.",
                    MessageAr = "مزامنة هذا المجال قيد التنفيذ بالفعل."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running selected synchronizations.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpPost, Route("run-all")]
        public async Task<IActionResult> RunAll()
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                var results = await _synchronisationServicePortail.RunAllAsync(admin);
                return Ok(results);
            }
            catch (InvalidOperationException ex)
            {
                return StatusCode(StatusCodes.Status409Conflict, new ApiBusinessErrorResponse
                {
                    Code = "sync_already_running",
                    Message = ex.Message,
                    MessageFr = "Une synchronisation de ce domaine est déjà en cours.",
                    MessageAr = "مزامنة هذا المجال قيد التنفيذ بالفعل."
                });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error running all active synchronizations.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpGet, Route("config")]
        public async Task<IActionResult> GetConfig()
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                var list = _gestionTypeSynchronisation.ListAllActif();
                var result = list.Select(ts => new
                {
                    nomObjet = ts.NomObjet,
                    libelle = ts.Libelle,
                    frequence = int.TryParse(ts.Frequence, out var f) ? f : 0,
                    heure = int.TryParse(ts.Heure, out var h) ? h : 0
                }).ToList();

                return Ok(result);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error getting synchronization configurations.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }

        [HttpPut, Route("config")]
        public async Task<IActionResult> UpdateConfig([FromBody] UpdateSynchronisationConfigDto dto)
        {
            try
            {
                var admin = await GetCurrentAdminAsync();
                if (admin == null) return Unauthorized();

                // Authorization check: only admin roles containing "1" can modify system configs
                if (admin.Statut != "1" || admin.Roles == null || !admin.Roles.Contains("1"))
                {
                    return Forbid();
                }

                if (dto == null || dto.Configurations == null)
                {
                    return BadRequest("Données de configuration manquantes.");
                }

                var traceService = new GestionAdminTrace<TypeSynchronisation>(_repository);

                foreach (var item in dto.Configurations)
                {
                    if (item.Frequence < 1)
                    {
                        return BadRequest(new ApiBusinessErrorResponse
                        {
                            Code = "sync_invalid_frequency",
                            Message = "La fréquence minimale autorisée est de 1 heure.",
                            MessageFr = "La fréquence minimale autorisée est de 1 heure.",
                            MessageAr = "الحد الأدنى للتكرار المسموح به هو ساعة واحدة."
                        });
                    }

                    if (item.Heure < 0 || item.Heure > 23)
                    {
                        return BadRequest(new ApiBusinessErrorResponse
                        {
                            Code = "sync_invalid_hour",
                            Message = "L'heure planifiée doit être comprise entre 00:00 et 23:00.",
                            MessageFr = "L'heure planifiée doit être comprise entre 00:00 et 23:00.",
                            MessageAr = "يجب أن يكون الوقت المجدول بين 00:00 و 23:00."
                        });
                    }

                    // Check if module exists in DB
                    var tsFilter = Builders<TypeSynchronisation>.Filter.Eq("NomObjet", item.NomObjet);
                    var existingTs = await _repository.typeSynchronisations.Find(tsFilter).FirstOrDefaultAsync();

                    if (existingTs == null)
                    {
                        return BadRequest(new ApiBusinessErrorResponse
                        {
                            Code = "sync_module_not_found",
                            Message = $"Le module de synchronisation {item.NomObjet} n'existe pas.",
                            MessageFr = $"Le module de synchronisation {item.NomObjet} n'existe pas.",
                            MessageAr = $"وحدة المزامنة {item.NomObjet} غير موجودة."
                        });
                    }

                    // Calculate before/after objects for trace
                    var beforeObj = new TypeSynchronisation
                    {
                        Id = existingTs.Id,
                        NomObjet = existingTs.NomObjet,
                        Libelle = existingTs.Libelle,
                        Frequence = existingTs.Frequence,
                        Heure = existingTs.Heure,
                        Force = existingTs.Force
                    };

                    var afterObj = new TypeSynchronisation
                    {
                        Id = existingTs.Id,
                        NomObjet = existingTs.NomObjet,
                        Libelle = existingTs.Libelle,
                        Frequence = item.Frequence.ToString(),
                        Heure = item.Heure.ToString(),
                        Force = existingTs.Force
                    };

                    // Update MongoDB document
                    var update = Builders<TypeSynchronisation>.Update
                        .Set(x => x.Frequence, item.Frequence.ToString())
                        .Set(x => x.Heure, item.Heure.ToString());

                    await _repository.typeSynchronisations.UpdateOneAsync(tsFilter, update);

                    // Recalculate scheduler planned time
                    DateTime baseDate = DateTime.Now;
                    string chDateProchainSync = string.Format("{0} {1}:00", baseDate.ToString("dd/MM/yyyy"), item.Heure.ToString().PadLeft(2, '0'));
                    DateTime dateProchainSync = DateTime.Parse(chDateProchainSync, CultureInfo.GetCultureInfo("fr")).AddHours(item.Frequence);
                    while (dateProchainSync < DateTime.Now)
                    {
                        dateProchainSync = dateProchainSync.AddHours(item.Frequence);
                    }

                    // Get last history or create a new one
                    var lastHistory = _gestionHistoSynchronisation.GetLastByNomObjet(item.NomObjet);
                    if (lastHistory == null)
                    {
                        lastHistory = new HistoSynchronisation
                        {
                            NomObjet = item.NomObjet,
                            Type = "PLANNED",
                            Etat = "1",
                            EstDernier = "1",
                            DateDebut = DateTime.UtcNow,
                            DateFin = DateTime.UtcNow,
                            DatePlanif = dateProchainSync.ToUniversalTime(),
                            Message = "Configuration initiale"
                        };
                        _gestionHistoSynchronisation.Create(lastHistory);
                    }
                    else
                    {
                        var histFilter = Builders<HistoSynchronisation>.Filter.Eq("_id", lastHistory.Id);
                        var histUpdate = Builders<HistoSynchronisation>.Update.Set(x => x.DatePlanif, dateProchainSync.ToUniversalTime());
                        await _repository.histoSynchronisations.UpdateOneAsync(histFilter, histUpdate);
                    }

                    // Log audit trace
                    var adminTrace = new AdminTrace
                    {
                        Admin = admin.Login,
                        Domaine = "Synchronisation",
                        IdAction = "UPDATE_SYNC_CONFIG",
                        LibelleAction = "Modifier planification automatique",
                        Message = $"Modification planification de {item.NomObjet}: Frequence={beforeObj.Frequence}h, Heure={beforeObj.Heure}:00 vers Frequence={item.Frequence}h, Heure={item.Heure}:00"
                    };
                    traceService.Insert(adminTrace, beforeObj, afterObj);
                }

                return Ok(new { Success = true, Message = "Configurations enregistrées avec succès." });
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error updating synchronization configurations.");
                return StatusCode(StatusCodes.Status500InternalServerError, ex.Message);
            }
        }
    }

    public class RunSyncRequest
    {
        public List<string> Modules { get; set; }
        public string UserLogin { get; set; }
    }

    public class UpdateSynchronisationConfigDto
    {
        public List<SynchronisationConfigItemDto> Configurations { get; set; }
    }

    public class SynchronisationConfigItemDto
    {
        public string NomObjet { get; set; }
        public int Frequence { get; set; }
        public int Heure { get; set; }
    }
}
