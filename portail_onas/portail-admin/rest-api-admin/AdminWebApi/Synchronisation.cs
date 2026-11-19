using ObjetMetier.Synchronisation;
using ObjetMetier.Notifications;
using System;
using System.Collections.Generic;
using System.Globalization;
using GestionMetier;
using GestionMetierGmf;
using GMF.GestionMetierGmf;
using IGestionMetier;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using ObjetMetier;
using MongoDB.Driver;

namespace AdminWebApi
{
    public class Synchronisation : ISynchroniserEngine
    {
        readonly MongoRepository _repository = null;
        IGestionAbonnement _gestionAbonnement;
        IGestionFacture _gestionFacture;
        IGestionNotification _gestionNotification;
        IGestionHistoReclamation _gestionHistoReclamation;
        IGestionHistoRoleClient _gestionHistoRoleClient;
        IGestionPointsDeComptage _gestionPointsDeComptage;
        IGestionTypesPrestation _gestionTypesPrestation;
        IGestionReleve _gestionReleve;
        IGestionUtilisateur _gestionUtilisateur;
        IGestionTypeSynchronisation _gestionTypeSynchronisation;
        IGestionHistoSynchronisation _gestionHistoSynchronisation;
        IGestionEncaissement _gestionEncaissement;
        IGestionReclamation _gestionReclamation;

        GestionGmfAbonnement _gestionGmfAbonnement;
        GestionGmfFacture _gestionGmfFacture;
        GestionGmfNotification _gestionGmfNotification;
        GestionGmfHistoReclamation _gestionGmfHistoReclamation;
        GestionGmfHistoRoleClient _gestionGmfHistoRoleClient;
        GestionGmfPointsDeComptage _gestionGmfPointsDeComptage;
        GestionGmfTypePrestation _gestionGmfTypesPrestation;
        GestionGmfReleve _gestionGmfReleve;
        GestionGmfUtilisateur _gestionGmfUtilisateur;
        GestionGmfEncaissement _gestionGmfEncaissement;
        GestionGmfSyntheseAbn _gestionGmfSyntheseAbn;
        IGestionAdminTrace<TypeSynchronisation> _gestionAdminTrace;

        private readonly ILogger _logger;

        public Synchronisation(string server, string dataBase, string user, string password, ILogger logger)
        {
            _repository = new MongoRepository(server, dataBase, user, password);
            _logger = logger;
            _gestionTypeSynchronisation = new GestionTypeSynchronisation(_repository);
            _gestionHistoSynchronisation = new GestionHistoSynchronisation(_repository);
            _gestionAdminTrace = new GestionAdminTrace<TypeSynchronisation>(_repository);
        }
        public Synchronisation(MongoRepository repository, ILogger logger)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _logger = logger ?? throw new ArgumentNullException(nameof(logger));
            _gestionTypeSynchronisation = new GestionTypeSynchronisation(_repository);
            _gestionHistoSynchronisation = new GestionHistoSynchronisation(_repository);
            _gestionAdminTrace = new GestionAdminTrace<TypeSynchronisation>(_repository);
        }

        public void SynchroniserToutSelonConfig(InitSynchro initSynchro)
        {

            if (initSynchro == null)
            {
                _repository.Client?.StartSession(); // ensures client is reachable or warm
                _gestionTypeSynchronisation = new GestionTypeSynchronisation(_repository);
                _gestionHistoSynchronisation = new GestionHistoSynchronisation(_repository);
                EnsureDevisTypeSynchronisationConfigured();
                List<TypeSynchronisation> listTS = _gestionTypeSynchronisation.ListAllActif();
                DateTime dateDebutSync = DateTime.Now;

                foreach (var ts in listTS)
                {

                    HistoSynchronisation histoSynch = _gestionHistoSynchronisation.GetLastByNomObjet(ts.NomObjet);
                    if (histoSynch == null ||
                        (histoSynch != null && dateDebutSync >= histoSynch.DatePlanif) ||
                        ts.Force.Equals("1")
                    )
                    {
                        HistoSynchronisation newHistSynch = null;
                        try
                        {
                            newHistSynch = ManageHistoSynchro(ts, dateDebutSync);
                            var result = SynchronisationTotal(ts.NomObjet, initSynchro, newHistSynch.Id.ToString());
                            newHistSynch.NombreElements = result.ProcessedCount;
                            newHistSynch.Etat = "1";
                            _gestionHistoSynchronisation.UpdateDernierHistoSynch(newHistSynch);
                        }
                        catch (Exception ex)
                        {
                            _logger.LogError(ex, $"Error synchronizing module '{ts.NomObjet}'.");
                            if (newHistSynch != null)
                            {
                                newHistSynch.Etat = "2";
                                newHistSynch.Message = "La synchronisation a échoué.";
                                newHistSynch.Erreur = ex.Message;
                                _gestionHistoSynchronisation.UpdateDernierHistoSynch(newHistSynch);
                            }
                        }
                    }
                }
            }
            else
            {
                foreach (var item in initSynchro.ListSynchronisationObject)
                {
                    try
                    {
                        _gestionAdminTrace = new GestionAdminTrace<TypeSynchronisation>(_repository);
                        SynchronisationTotal(item.NomObjet, initSynchro, null);
                    }
                    catch (Exception ex)
                    {
                        _logger.LogError(ex, $"Error synchronizing module '{item.NomObjet}' for user.");
                    }
                }
            }

        }

        private HistoSynchronisation ManageHistoSynchro(TypeSynchronisation ts, DateTime dateDebutSync)
        {
            HistoSynchronisation newHistSynch = new HistoSynchronisation
            {
                Type = ts.Force.Equals("1") ? "FORCED" : "PLANNED",
                NomObjet = ts.NomObjet,
                Etat = "0",
                DateDebut = dateDebutSync.ToUniversalTime(),
                EstDernier = "0",
            };
            String chDateProchainSync = String.Format("{0} {1}:00", dateDebutSync.ToString("dd/MM/yyyy"), ts.Heure.PadLeft(2, '0'));
            DateTime dateProchainSync = DateTime.Parse(chDateProchainSync, CultureInfo.GetCultureInfo("fr")).AddHours(Convert.ToInt32(ts.Frequence));
            while (dateProchainSync < DateTime.Now)
            {
                dateProchainSync = dateProchainSync.AddHours(Convert.ToDouble(ts.Frequence));
            }
            newHistSynch.DatePlanif = dateProchainSync.ToUniversalTime(); ;
            if (ts.Force.Equals("1"))
            {
                ts.Force = "0";
                _gestionTypeSynchronisation.UpdateForce(ts);
            }
            _gestionHistoSynchronisation.Create(newHistSynch);
            return newHistSynch;
        }

        public SynchronisationTotalResult SynchronisationTotal(string nomObjet, InitSynchro initSynchro, string numLot)
        {
            int processedCount;
            Dictionary<string, int> details = null;

            switch (nomObjet)
            {
                case "UTL":
                    int utilisateursCount = SynchroniserUtilisateurs(initSynchro);
                    int rolesCount = SynchroniserRolesUtilisateurs(initSynchro);
                    processedCount = utilisateursCount + rolesCount;
                    details = new Dictionary<string, int>
                    {
                        ["utilisateurs"] = utilisateursCount,
                        ["roles"] = rolesCount
                    };
                    break;

                case "ABN":
                    processedCount = SynchroniserAbonnements(initSynchro);
                    break;

                case "PDL":
                    processedCount = SynchroniserPointsDeLivraison(initSynchro);
                    break;

                case "HREL":
                    processedCount = SynchroniserHistoReleve(initSynchro);
                    break;

                case "HFACT":
                    processedCount = SynchroniserHistoFacture(initSynchro);
                    break;

                case "HRECLAM":
                    processedCount = SynchroniserHistoReclamation(initSynchro);
                    break;

                case "IMPY":
                    processedCount = SynchroniserImpayees(initSynchro);
                    break;

                case "ENC":
                    processedCount = SynchroniserEncaissement(initSynchro);
                    break;

                case "RECLAM":
                    processedCount = SynchroniserReclamation(initSynchro, numLot);
                    break;

                case "NOTIF":
                    processedCount = SynchroniserNotification(initSynchro);
                    break;

                case "DEVIS":
                    processedCount = SynchroniserDevis(initSynchro);
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(nomObjet), nomObjet, "Module de synchronisation non supporté.");
            }

            return new SynchronisationTotalResult
            {
                ProcessedCount = processedCount,
                Details = details
            };
        }

        private int SynchroniserUtilisateurs(InitSynchro initSynchro)
        {
            _logger.LogInformation("Début synchro des utilisateurs à :" + DateTime.Now.ToLongTimeString());
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.Utilisateur);
            }

            IGestionUtilisateur _gestionUtilisateur = new GestionUtilisateur(_repository);
            var _gestionGmfUtilisateur = new GestionGmfUtilisateur();
            List<Utilisateur> listUtl = new List<Utilisateur>();

            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                listUtl = _gestionGmfUtilisateur.ListUtilisateurDepuisGmf();

                foreach (var utl in listUtl)
                {
                    utl.FName = utl.FName?.Trim();
                    utl.LName = utl.LName?.Trim();
                    utl.Name = utl.Name?.Trim();
                    if (string.IsNullOrEmpty(utl.Name))
                    {
                        utl.Name = $"{utl.FName} {utl.LName}".Trim();
                    }
                    if (string.IsNullOrEmpty(utl.Mdp))
                    {
                        _logger.LogWarning("Utilisateur SIC sans mot de passe synchronisable. IdBase={IdBase}, Login={Login}", utl.IdBase, utl.Login);
                    }
                }

                _gestionUtilisateur.DeleteAll();
            }
            else
            {
                string login = initSynchro.Utilisateur.Login;
                listUtl = _gestionGmfUtilisateur.ListUtilisateurByUserDepuisGmf(login);

                foreach (var utl in listUtl)
                {
                    utl.FName = utl.FName?.Trim();
                    utl.LName = utl.LName?.Trim();
                    utl.Name = utl.Name?.Trim();
                    if (string.IsNullOrEmpty(utl.Name))
                    {
                        utl.Name = $"{utl.FName} {utl.LName}".Trim();
                    }
                    if (string.IsNullOrEmpty(utl.Mdp))
                    {
                        _logger.LogWarning("Utilisateur SIC sans mot de passe synchronisable. IdBase={IdBase}, Login={Login}", utl.IdBase, utl.Login);
                    }
                }

                _gestionUtilisateur.DeleteAll();
            }

            _gestionUtilisateur.CreateMany(listUtl);
            _logger.LogInformation(String.Format("Fin synchro des utilisateurs avec {0} utilisateurs à : {1}", listUtl.Count, DateTime.Now.ToLongTimeString()));
            return listUtl.Count;
        }

        private int SynchroniserRolesUtilisateurs(InitSynchro initSynchro)
        {
            _logger.LogInformation("Début synchro des roles utilisateur à :" + DateTime.Now.ToLongTimeString());
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.HistoRoleClient);
            }
            IGestionHistoRoleClient _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
            GestionGmfHistoRoleClient _gestionGmfHistoRoleClient = new GestionGmfHistoRoleClient();
            List<HistoRoleClient> listHRC = new List<HistoRoleClient>();

            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                _gestionHistoRoleClient.DeleteAll();
                listHRC = _gestionGmfHistoRoleClient.ListHistoRoleClientDepuisGmf();

            }
            else
            {
                _gestionHistoRoleClient.DeleteByUser(initSynchro.Utilisateur.Login);
                listHRC = _gestionGmfHistoRoleClient.ListHistoRoleClientByUserDepuisGmf(initSynchro.Utilisateur.Login, -1);
            }
            _gestionHistoRoleClient.CreateMany(listHRC);
            _logger.LogInformation(String.Format("Fin synchro des roles utilisateurs avec {0} roles à : {1}", listHRC.Count, DateTime.Now.ToLongTimeString()));
            return listHRC.Count;
        }

        private int SynchroniserAbonnements(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.Contrat);
            }
            _logger.LogInformation("Début synchro des abonnements à :" + DateTime.Now.ToLongTimeString());
            _gestionGmfSyntheseAbn = new GestionGmfSyntheseAbn();
            _gestionAbonnement = new GestionAbonnement(_repository);
            SyntheseAbn syntheseAbn = new SyntheseAbn();
            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                _gestionAbonnement.DeleteAll();
                syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlDepuisGmf();
            }
            else
            {
                _gestionAbonnement.DeleteByUser(initSynchro.Utilisateur.Login);
                syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlByUserDepuisGmf(initSynchro.Utilisateur.Login, -1);
            }
            _gestionAbonnement.CreateMany(syntheseAbn.ListAbonnement);
            _logger.LogInformation(String.Format("Fin synchro des abonnements avec {0} Contrats à : {1}", syntheseAbn.ListAbonnement.Count, DateTime.Now.ToLongTimeString()));
            return syntheseAbn.ListAbonnement.Count;
        }

        private int SynchroniserPointsDeLivraison(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.PointsDeComptage);
            }
            _logger.LogInformation("Début synchro des points de livraison à :" + DateTime.Now.ToLongTimeString());
            _gestionGmfSyntheseAbn = new GestionGmfSyntheseAbn();
            _gestionPointsDeComptage = new GestionPointsDeComptage(_repository);
            SyntheseAbn syntheseAbn = new SyntheseAbn();
            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                _gestionPointsDeComptage.DeleteAll();
                syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlDepuisGmf();
            }
            else
            {
                _gestionPointsDeComptage.DeleteByUser(initSynchro.Utilisateur.Login);
                syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlByUserDepuisGmf(initSynchro.Utilisateur.Login, -1);
            }
            _gestionPointsDeComptage.CreateMany(syntheseAbn.ListPointsDeComptage);
            _logger.LogInformation(String.Format("Fin synchro des points de livraison avec {0} PDLs à : {1}", syntheseAbn.ListPointsDeComptage.Count, DateTime.Now.ToLongTimeString()));
            return syntheseAbn.ListPointsDeComptage.Count;
        }

        private int SynchroniserHistoReleve(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.HistoReleves);
            }
            _logger.LogInformation("Début synchro des relèves à :" + DateTime.Now.ToLongTimeString());
            _gestionReleve = new GestionReleve(_repository);
            _gestionGmfReleve = new GestionGmfReleve();
            List<Releve> listRel = new List<Releve>();
            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                _gestionReleve.DeleteAll();
                listRel = _gestionGmfReleve.ListReleveDepuisGmf();
            }
            else
            {
                _gestionReleve.DeleteByUser(initSynchro.Utilisateur.Login);
                listRel = _gestionGmfReleve.ListReleveByUserDepuisGmf(initSynchro.Utilisateur.Login, -1);
            }
            _gestionReleve.CreateMany(listRel);
            _logger.LogInformation(String.Format("Fin synchro des relèves avec {0} relèves à : {1}", listRel.Count, DateTime.Now.ToLongTimeString()));
            return listRel.Count;
        }

        private int SynchroniserHistoFacture(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.HistoFactures);
            }
            _logger.LogInformation("Début synchro de l'historique des factures à :" + DateTime.Now.ToLongTimeString());
            _gestionFacture = new GestionFacture(_repository);
            _gestionGmfFacture = new GestionGmfFacture();
            List<Facture> listFact = new List<Facture>();
            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                _gestionFacture.DeleteAllHisto();
                listFact = _gestionGmfFacture.ListHistoFacturesDepuisGmf();
            }
            else
            {
                _gestionFacture.DeleteHistoByUser(initSynchro.Utilisateur.Login);
                listFact = _gestionGmfFacture.ListHistoFacturesByUserDepuisGmf(initSynchro.Utilisateur.Login, -1);
            }
            _gestionFacture.CreateMany(listFact);
            _logger.LogInformation(String.Format("Fin synchro de l'historique des factures avec {0} factures à : {1}", listFact.Count, DateTime.Now.ToLongTimeString()));
            return listFact.Count;
        }

        private int SynchroniserHistoReclamation(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.HistReclamation);
            }
            _logger.LogInformation("Début synchro des histo réclamation à :" + DateTime.Now.ToLongTimeString());
            _gestionHistoReclamation = new GestionHistoReclamation(_repository);
            _gestionGmfHistoReclamation = new GestionGmfHistoReclamation();
            List<HistoReclamation> listHReclam = new List<HistoReclamation>();
            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                _gestionHistoReclamation.DeleteAll();
                listHReclam = _gestionGmfHistoReclamation.ListReclamationDepuisGmf();
            }
            else
            {
                _gestionHistoReclamation.DeleteByUser(initSynchro.Utilisateur.Login);
                listHReclam = _gestionGmfHistoReclamation.ListReclamationByUserDepuisGmf(initSynchro.Utilisateur.Login, -1);
            }
            _gestionHistoReclamation.CreateMany(listHReclam);
            _logger.LogInformation(String.Format("Fin synchro des histo réclamations avec {0} réclamations à : {1}", listHReclam.Count, DateTime.Now.ToLongTimeString()));
            return listHReclam.Count;
        }

        private int SynchroniserNotification(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                //TODO DomaineEnum add Notification
                AjoutAdminTrace(initSynchro, DomaineEnum.Notification);
            }
            
            string login = (initSynchro != null && initSynchro.Utilisateur != null) ? initSynchro.Utilisateur.Login : null;
            bool isUserMode = !string.IsNullOrEmpty(login);

            _logger.LogInformation($"Début synchronisation notifications SIC en mode {(isUserMode ? "USER (" + login + ")" : "GLOBAL")}");
            _gestionNotification = new GestionNotification(_repository);
            _gestionGmfNotification = new GestionGmfNotification();
            
            List<Notification> listNotif = new List<Notification>();
            if (!isUserMode)
            {
                listNotif = _gestionGmfNotification.ListNotificationsDepuisGmf();
            }
            else
            {
                listNotif = _gestionGmfNotification.ListNotificationsByUserDepuisGmf(login, -1);
            }

            _logger.LogInformation($"Notifications SIC récupérées de GMF. Count={listNotif.Count}");

            // 1. Snapshot read states
            var readStates = _gestionNotification.GetSicReadStates(login);
            _logger.LogInformation($"Nombre de read states sauvegardés : {readStates.Count}");

            // 2. Delete existing SIC notifications
            if (!isUserMode)
            {
                _gestionNotification.DeleteAllSicNotifications();
                _logger.LogInformation("Anciennes notifications SIC globales supprimées");
            }
            else
            {
                _gestionNotification.DeleteSicNotificationsByUser(login);
                _logger.LogInformation($"Anciennes notifications SIC pour l'utilisateur {login} supprimées");
            }

            var notificationsToInsert = new List<Notification>();

            foreach (var sicNotif in listNotif)
            {
                if (sicNotif.SourceType != "SIC")
                {
                    _logger.LogWarning($"Notification ignorée : SourceType {sicNotif.SourceType} différent de SIC");
                    continue;
                }

                Notification builtNotif = null;
                switch (sicNotif.TypeNotificationSic)
                {
                    case "DEVIS_BRANCHEMENT":
                        builtNotif = BuildQuoteNotification(sicNotif);
                        break;
                    case "FACTURE":
                        builtNotif = BuildInvoiceNotification(sicNotif);
                        break;
                    case "PAIEMENT":
                        builtNotif = BuildPaymentNotification(sicNotif);
                        break;
                    case "TRAVAUX":
                        builtNotif = BuildWorkNotification(sicNotif);
                        break;
                    default:
                        _logger.LogWarning($"TypeNotificationSic inconnu : {sicNotif.TypeNotificationSic} pour Usr={sicNotif.Usr}, IdNotificationSic={sicNotif.IdNotificationSic}");
                        break;
                }

                if (builtNotif != null)
                {
                    if (readStates.TryGetValue(builtNotif.IdNotificationSic, out var state))
                    {
                        builtNotif.IsRead = state.IsRead;
                        builtNotif.ReadAt = state.ReadAt;
                    }
                    else
                    {
                        builtNotif.IsRead = false;
                        builtNotif.ReadAt = null;
                    }
                    notificationsToInsert.Add(builtNotif);
                }
            }

            if (notificationsToInsert.Count > 0)
            {
                _gestionNotification.CreateMany(notificationsToInsert);
            }

            _logger.LogInformation($"Fin synchronisation notifications SIC. Processed={notificationsToInsert.Count}");
            return notificationsToInsert.Count;
        }

        private int SynchroniserDevis(InitSynchro initSynchro)
        {
            _logger.LogInformation("Début synchronisation des devis SIC à : " + DateTime.Now.ToLongTimeString());
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.Devis);
            }

            var syncService = new GestionMetier.PaiementDevis.GestionDevisSynchronisation(_repository);
            string targetLogin = initSynchro?.Utilisateur?.Login;
            var result = syncService.SynchroniserDevis(targetLogin);

            _logger.LogInformation($"Fin synchronisation devis SIC : Processed={result.ProcessedCount} (Insérés={result.QuotesInserted}, Mis à jour={result.QuotesUpdated}, Non résolus={result.QuotesUnresolved}, Ambigus={result.QuotesAmbiguous}, Recalculés désactivés={result.QuotesRecalculatedDeactivated}) à : {DateTime.Now.ToLongTimeString()}");
            return result.ProcessedCount;
        }

        private void EnsureDevisTypeSynchronisationConfigured()
        {
            try
            {
                var filter = Builders<TypeSynchronisation>.Filter.Eq(t => t.NomObjet, "DEVIS");
                var existing = _repository.typeSynchronisations.Find(filter).FirstOrDefault();
                if (existing == null)
                {
                    _repository.typeSynchronisations.InsertOne(new TypeSynchronisation
                    {
                        NomObjet = "DEVIS",
                        Libelle = "Synchronisation des devis de branchement",
                        Frequence = "1",
                        Heure = "02",
                        Force = "0"
                    });
                    _logger.LogInformation("Module de synchronisation 'DEVIS' initialisé avec succès dans typesynchronisations.");
                }
            }
            catch (Exception ex)
            {
                _logger.LogWarning(ex, "Impossible d'initialiser le module 'DEVIS' dans typesynchronisations.");
            }
        }

        private int SynchroniserImpayees(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.Impayees);
            }
            _logger.LogInformation("Début synchro des impayées à :" + DateTime.Now.ToLongTimeString());
            _gestionFacture = new GestionFacture(_repository);
            _gestionGmfFacture = new GestionGmfFacture();
            List<Facture> listImpay = new List<Facture>();
            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                _gestionFacture.DeleteAllImpayees();
                listImpay = _gestionGmfFacture.ListImpayeesDepuisGmf();
            }
            else
            {
                _gestionFacture.DeleteImpayeesByUser(initSynchro.Utilisateur.Login);
                listImpay = _gestionGmfFacture.ListImpayeesByUserDepuisGmf(initSynchro.Utilisateur.Login, -1);
            }
            _gestionFacture.CreateMany(listImpay);
            _logger.LogInformation(String.Format("Fin synchro des impayéess avec {0} factures à : {1}", listImpay.Count, DateTime.Now.ToLongTimeString()));
            return listImpay.Count;
        }

        private int SynchroniserEncaissement(InitSynchro initSynchro)
        {
            if (initSynchro != null)
            {
                AjoutAdminTrace(initSynchro, DomaineEnum.Paiement);
            }
            _logger.LogInformation("Début synchro des encaissement WEB à :" + DateTime.Now.ToLongTimeString());
            _gestionEncaissement = new GestionEncaissement(_repository);
            _gestionGmfEncaissement = new GestionGmfEncaissement();
            List<Encaissement> listEnc = new List<Encaissement>();
            if (initSynchro == null || initSynchro.Utilisateur == null)
            {
                listEnc = _gestionEncaissement.ListASynchroniser();
            }
            else
            {
                listEnc = _gestionEncaissement.ListByUserASynchroniser(initSynchro.Utilisateur.Login);
            }
            int i = 0;
            foreach (var enc in listEnc)
            {
                try
                {
                    _gestionGmfEncaissement.AddEncaissement(enc);
                    if (!string.IsNullOrEmpty(enc.IdBase))
                    {
                        _gestionEncaissement.UdpdateSynch(enc);
                        i++;
                    }
                }
                catch (System.Exception) { }
            }
            _logger.LogInformation(String.Format("Fin synchro des encaissements WEB avec {0} encaissements à : {1}", i, DateTime.Now.ToLongTimeString()));
            return i;
        }

        private int SynchroniserReclamation(InitSynchro initSynchro, string numLot)
        {
            if (initSynchro == null)
            {
                _logger.LogInformation("Début synchro des réclamations WEB à :" + DateTime.Now.ToLongTimeString());
                _gestionReclamation = new GestionReclamation(_repository);
                int nbreReclamSynchro = _gestionReclamation.SynchroniserReclamationsApprouvees(numLot);
                _logger.LogInformation(String.Format("Fin synchro des réclamation WEB avec {0} réclamations à : {1}", nbreReclamSynchro, DateTime.Now.ToLongTimeString()));
                return nbreReclamSynchro;
            }
            return 0;
        }

        private void AjoutAdminTrace(InitSynchro initSynchro, DomaineEnum domaineEnum)
        {
            AdminTrace adminTrace = new AdminTrace
            {
                Admin = initSynchro.Administrateur.Login,
                DateAction = DateTime.Now.ToString(),
                Domaine = domaineEnum.ToString(),
                IdAction = ((int)ActionEnum.ForcerSynchro).ToString(),
                LibelleAction = ActionEnum.ForcerSynchro.ToString(),
                Message = initSynchro.Utilisateur != null ? "Synchronisation pour " + initSynchro.Utilisateur.Login : "Synchronisation pour tous les utilisateurs"
            };
            _gestionAdminTrace.Insert(adminTrace, null, null);
        }

        private Notification BuildQuoteNotification(Notification sicNotification)
        {
            if (string.IsNullOrEmpty(sicNotification.NumeroPrestationSic))
            {
                _logger.LogWarning($"NumeroPrestationSic est vide pour Usr={sicNotification.Usr}, IdNotificationSic={sicNotification.IdNotificationSic}");
                return null;
            }

            var filter = Builders<ObjetMetier.Branchement.Branchement>.Filter.And(
                Builders<ObjetMetier.Branchement.Branchement>.Filter.Eq(b => b.NumeroPrestationSic, sicNotification.NumeroPrestationSic),
                Builders<ObjetMetier.Branchement.Branchement>.Filter.Eq(b => b.Usr, sicNotification.Usr)
            );

            var branchement = _repository.branchements.Find(filter).FirstOrDefault();
            if (branchement == null)
            {
                _logger.LogWarning($"Branchement introuvable pour NumeroPrestationSic={sicNotification.NumeroPrestationSic}, Usr={sicNotification.Usr}, IdNotificationSic={sicNotification.IdNotificationSic}");
                return null;
            }

            DateTime? createdDate = null;
            if (!string.IsNullOrEmpty(sicNotification.Date) && DateTime.TryParse(sicNotification.Date, out var parsedDate))
            {
                createdDate = parsedDate;
            }
            else
            {
                createdDate = DateTime.UtcNow;
            }

            return new Notification
            {
                SourceType = "SIC",
                Usr = sicNotification.Usr,
                NumeroPrestationSic = sicNotification.NumeroPrestationSic,
                IdNotificationSic = sicNotification.IdNotificationSic,
                TypeNotificationSic = sicNotification.TypeNotificationSic,
                DemandeId = branchement.Id.ToString(),
                NumeroDemande = branchement.NumeroDemande,
                EventType = "QUOTE_READY",
                ActionType = "PAY_QUOTE",
                ActionTargetId = branchement.Id.ToString(),
                TitleFr = "Devis de branchement disponible",
                TitleAr = "عرض سعر الربط متاح",
                MessageFr = $"Le devis associé à votre demande de branchement numéro {branchement.NumeroDemande} est disponible. Vous pouvez désormais le consulter et procéder au paiement.",
                MessageAr = $"أصبح عرض السعر المرتبط بطلب الربط رقم {branchement.NumeroDemande} متاحا. يمكنكم الآن الاطلاع عليه وإتمام عملية الدفع.",
                CreatedAt = createdDate,
                IsRead = false,
                ReadAt = null
            };
        }

        private Notification BuildInvoiceNotification(Notification sicNotification)
        {
            _logger.LogInformation($"Type prévu (FACTURE) mais traitement non implémenté pour Usr={sicNotification.Usr}, IdNotificationSic={sicNotification.IdNotificationSic}");
            return null;
        }

        private Notification BuildPaymentNotification(Notification sicNotification)
        {
            _logger.LogInformation($"Type prévu (PAIEMENT) mais traitement non implémenté pour Usr={sicNotification.Usr}, IdNotificationSic={sicNotification.IdNotificationSic}");
            return null;
        }

        private Notification BuildWorkNotification(Notification sicNotification)
        {
            _logger.LogInformation($"Type prévu (TRAVAUX) mais traitement non implémenté pour Usr={sicNotification.Usr}, IdNotificationSic={sicNotification.IdNotificationSic}");
            return null;
        }
    }
}