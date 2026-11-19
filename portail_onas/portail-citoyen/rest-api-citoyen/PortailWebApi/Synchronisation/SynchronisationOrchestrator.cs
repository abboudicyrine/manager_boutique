using ObjetMetier.Synchronisation;
using IGestionMetier.Synchronisation;
using GestionMetier.Synchronisation;
using GMF.GestionMetierGmf.Synchronisation;
using ObjetMetier.Notifications;
using IGestionMetier.Notifications;
using System;
using System.Collections.Generic;
using GestionMetier;
using GestionMetier.Notifications;
using GestionMetierGmf;
using GMF.GestionMetierGmf;
using GMF.GestionMetierGmf.Notifications;
using IGestionMetier;
using Microsoft.Extensions.Logging;
using ObjetMetier;
using MongoDB.Driver;

namespace PortailWebApi.Synchronisation
{
    public class SynchronisationOrchestrator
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

        private readonly ILogger _logger;

        public SynchronisationOrchestrator(string server, string dataBase, string user, string password, ILogger logger)
        {
            _repository = new MongoRepository(server, dataBase, user, password);
            _logger = logger;
        }

        public void SynchroniserToutSelonConfig()
        {
            _logger.LogInformation("Etape 02");
            _gestionTypeSynchronisation = new GestionTypeSynchronisation(_repository);
            _gestionHistoSynchronisation = new GestionHistoSynchronisation(_repository);
            _logger.LogInformation("Etape 03");
            List<TypeSynchronisation> listTS = _gestionTypeSynchronisation.ListAllActif();
            _logger.LogInformation("Etape 04 : " + listTS.Count);
            foreach (var ts in listTS)
            {
                HistoSynchronisation histoSynch = _gestionHistoSynchronisation.GetLastByNomObjet(ts.NomObjet);
                if (histoSynch == null ||
                    (histoSynch != null && ((DateTime.Now - histoSynch.DateDebut).Hours) > Convert.ToInt32(ts.Frequence)) ||
                    ts.Force.Equals("1")
                )
                {

                    HistoSynchronisation newHistSynch = new HistoSynchronisation
                    {
                        Type = ts.Force.Equals("1") ? "FORCED" : "PLANNED",
                        NomObjet = ts.NomObjet,
                        Etat = "0",
                        DateDebut = DateTime.Now,
                        EstDernier = "0",
                    };
                    if (ts.Force.Equals("1"))
                    {
                        ts.Force = "0";
                        _gestionTypeSynchronisation.UpdateForce(ts);
                    }
                    _gestionHistoSynchronisation.Create(newHistSynch);
                    switch (ts.NomObjet)
                    {
                        case "UTL":
                            _logger.LogInformation("Début synchro des utilisateur à :" + DateTime.Now.ToLongTimeString());
                            IGestionUtilisateur _gestionUtilisateur = new GestionUtilisateur(_repository);
                            var _gestionGmfUtilisateur = new GestionGmfUtilisateur();
                            _gestionUtilisateur.DeleteAll();
                            List<Utilisateur> listUtl = _gestionGmfUtilisateur.ListUtilisateurDepuisGmf();
                            string hashedpasswd = null;
                            int i2 = 0;
                            foreach (var utl in listUtl)
                            {
                                hashedpasswd = Utility.HashPassword(utl.Mdp);
                                utl.Mdp = hashedpasswd;
                                i2++;
                            }
                            _gestionUtilisateur.CreateMany(listUtl);
                            IGestionHistoRoleClient _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
                            var _gestionGmfHistoRoleClient = new GestionGmfHistoRoleClient();
                            _gestionHistoRoleClient.DeleteAll();
                            List<HistoRoleClient> listHRC = _gestionGmfHistoRoleClient.ListHistoRoleClientDepuisGmf();
                            _gestionHistoRoleClient.CreateMany(listHRC);
                            _logger.LogInformation(String.Format("Fin synchro des utilisateurs avec {0} utilisateurs à : {1}", listUtl.Count, DateTime.Now.ToLongTimeString()));
                            break;
                        case "ABN":
                            _logger.LogInformation("Début synchro des abonnements pdl à :" + DateTime.Now.ToLongTimeString());
                            _gestionGmfSyntheseAbn = new GestionGmfSyntheseAbn();
                            SyntheseAbn syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlDepuisGmf();
                            _gestionAbonnement = new GestionAbonnement(_repository);
                            _gestionAbonnement.DeleteAll();
                            List<Abonnement> listAbn = syntheseAbn.ListAbonnement;
                            _gestionAbonnement.CreateMany(listAbn);
                            _logger.LogInformation(String.Format("Fin synchro des abonnements avec {0} abonnements à : {1}", listAbn.Count, DateTime.Now.ToLongTimeString()));
                            _logger.LogInformation("Début synchro des PDL à :" + DateTime.Now.ToLongTimeString());
                            _gestionPointsDeComptage = new GestionPointsDeComptage(_repository);
                            _gestionPointsDeComptage.DeleteAll();
                            List<PointsDeComptage> listPdl = syntheseAbn.ListPointsDeComptage;
                            _gestionPointsDeComptage.CreateMany(listPdl);
                            _logger.LogInformation(String.Format("Fin synchro des PDL avec {0} PDLs à : {1}", listPdl.Count, DateTime.Now.ToLongTimeString()));
                            break;
                        case "HREL":
                            _logger.LogInformation("Début synchro des relèves à :" + DateTime.Now.ToLongTimeString());
                            _gestionReleve = new GestionReleve(_repository);
                            _gestionGmfReleve = new GestionGmfReleve();
                            _gestionReleve.DeleteAll();
                            List<Releve> listRel = _gestionGmfReleve.ListReleveDepuisGmf();
                            _gestionReleve.CreateMany(listRel);
                            _logger.LogInformation(String.Format("Fin synchro des relèves avec {0} relèves à : {1}", listRel.Count, DateTime.Now.ToLongTimeString()));
                            break;
                        case "HFACT":
                            _logger.LogInformation("Début synchro de l'historique des factures à :" + DateTime.Now.ToLongTimeString());
                            _gestionFacture = new GestionFacture(_repository);
                            _gestionGmfFacture = new GestionGmfFacture();
                            _gestionFacture.DeleteAllHisto();
                            List<Facture> listFact = _gestionGmfFacture.ListHistoFacturesDepuisGmf();
                            _gestionFacture.CreateMany(listFact);
                            _logger.LogInformation(String.Format("Fin synchro de l'historique des factures avec {0} factures à : {1}", listFact.Count, DateTime.Now.ToLongTimeString()));
                            break;
                        case "HRECLAM":
                            _logger.LogInformation("Début synchro des histo réclamation à :" + DateTime.Now.ToLongTimeString());
                            _gestionHistoReclamation = new GestionHistoReclamation(_repository);
                            _gestionGmfHistoReclamation = new GestionGmfHistoReclamation();
                            _gestionHistoReclamation.DeleteAll();
                            List<HistoReclamation> listHReclam = _gestionGmfHistoReclamation.ListReclamationDepuisGmf();
                            _gestionHistoReclamation.CreateMany(listHReclam);
                            _logger.LogInformation(String.Format("Fin synchro des histo réclamations avec {0} réclamations à : {1}", listHReclam.Count, DateTime.Now.ToLongTimeString()));
                            break;
                        case "NOTIF":
                            _logger.LogInformation("Début synchronisation notifications SIC en mode GLOBAL");
                            _gestionNotification = new GestionNotification(_repository);
                            _gestionGmfNotification = new GestionGmfNotification();
                            List<Notification> listnotif = _gestionGmfNotification.ListNotificationsDepuisGmf();
                            _logger.LogInformation($"Notifications SIC récupérées de GMF. Count={listnotif.Count}");

                            var readStates = _gestionNotification.GetSicReadStates();
                            _logger.LogInformation($"Nombre de read states sauvegardés : {readStates.Count}");

                            _gestionNotification.DeleteAllSicNotifications();
                            _logger.LogInformation("Anciennes notifications SIC supprimées");

                            var notificationsToInsert = new List<Notification>();

                            foreach (var sicNotif in listnotif)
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

                            _gestionNotification.CreateMany(notificationsToInsert);
                            _logger.LogInformation($"Fin synchronisation notifications SIC. Processed={notificationsToInsert.Count}");
                            break;
                        case "IMPY":
                            _logger.LogInformation("Début synchro des impayées à :" + DateTime.Now.ToLongTimeString());
                            _gestionFacture = new GestionFacture(_repository);
                            _gestionGmfFacture = new GestionGmfFacture();
                            _gestionFacture.DeleteAllImpayees();
                            List<Facture> listImpay = _gestionGmfFacture.ListImpayeesDepuisGmf();
                            _gestionFacture.CreateMany(listImpay);
                            _logger.LogInformation(String.Format("Fin synchro des impayéess avec {0} factures à : {1}", listImpay.Count, DateTime.Now.ToLongTimeString()));
                            break;
                        case "ENC":
                            _logger.LogInformation("Début synchro des encaissement WEB à :" + DateTime.Now.ToLongTimeString());
                            _gestionEncaissement = new GestionEncaissement(_repository);
                            _gestionGmfEncaissement = new GestionGmfEncaissement();
                            List<Encaissement> listEnc = _gestionEncaissement.ListASynchroniser();
                            int i = 0;
                            foreach (var enc in listEnc)
                            {
                                try
                                {
                                    _gestionGmfEncaissement.AddEncaissement(enc);
                                    _gestionEncaissement.UdpdateSynch(enc);
                                    i++;
                                }
                                catch (System.Exception) { }

                            }
                            _logger.LogInformation(String.Format("Fin synchro des encaissements WEB avec {0} encaissements à : {1}", i, DateTime.Now.ToLongTimeString()));
                            break;
                        case "RECLAM":
                            _logger.LogInformation("Début synchro des réclamations WEB à :" + DateTime.Now.ToLongTimeString());
                            _logger.LogInformation(String.Format("Fin synchro des réclamation WEB avec {0} réclamations à : {1}", 0, DateTime.Now.ToLongTimeString()));
                            break;
                        default:
                            break;
                    }
                    _gestionHistoSynchronisation.UpdateDernierHistoSynch(newHistSynch);
                }
            }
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