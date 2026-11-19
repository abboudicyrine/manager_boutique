using ObjetMetier.Synchronisation;
using IGestionMetier.Synchronisation;
using GMF.GestionMetierGmf.Synchronisation;
using ObjetMetier.Notifications;
using IGestionMetier.Notifications;
using GestionMetier.Notifications;
using MongoDB.Driver;
using System;
using System.Collections.Generic;
using System.Text;
using GestionMetierGmf;
using GMF.GestionMetierGmf;
using GMF.GestionMetierGmf.Notifications;
using IGestionMetier;
using Microsoft.Extensions.Options;
using ObjetMetier;

namespace GestionMetier.Synchronisation
{
    public class GestionSynchronisation : IGestionSynchronisation
    {
        readonly MongoRepository _repository = null;
        IGestionAbonnement _gestionAbonnement;
        IGestionFacture _gestionFacture;
        IGestionHistoReclamation _gestionHistoReclamation;
        IGestionHistoRoleClient _gestionHistoRoleClient;
        IGestionPointsDeComptage _gestionPointsDeComptage;
        IGestionTypesPrestation _gestionTypesPrestation;
        IGestionReleve _gestionReleve;
        IGestionUtilisateur _gestionUtilisateur;
        IGestionTypeSynchronisation _gestionTypeSynchronisation;
        IGestionHistoSynchronisation _gestionHistoSynchronisation;
        IGestionEncaissement _gestionEncaissement;
        IGestionNotification _gestionNotification;

        GestionGmfAbonnement _gestionGmfAbonnement;
        GestionGmfFacture _gestionGmfFacture;
        GestionGmfHistoReclamation _gestionGmfHistoReclamation;
        GestionGmfHistoRoleClient _gestionGmfHistoRoleClient;
        GestionGmfPointsDeComptage _gestionGmfPointsDeComptage;
        GestionGmfTypePrestation _gestionGmfTypesPrestation;
        GestionGmfReleve _gestionGmfReleve;
        GestionGmfUtilisateur _gestionGmfUtilisateur;
        GestionGmfEncaissement _gestionGmfEncaissement;
        GestionGmfSyntheseAbn _gestionGmfSyntheseAbn;
        GestionGmfNotification _gestionGmfNotification;

        public GestionSynchronisation(MongoRepository repository)
        {
            _repository = repository;
        }

        

        public void SynchroniserByUserAndContrat(Abonnement abn)
        {
            _gestionAbonnement = new GestionAbonnement(_repository);
            _gestionFacture = new GestionFacture(_repository);
            _gestionHistoReclamation = new GestionHistoReclamation(_repository);
            _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
            _gestionPointsDeComptage = new GestionPointsDeComptage(_repository);
            _gestionReleve = new GestionReleve(_repository);
            _gestionNotification = new GestionNotification(_repository);

            _gestionGmfFacture = new GestionGmfFacture();
            _gestionGmfHistoReclamation = new GestionGmfHistoReclamation();
            _gestionGmfHistoRoleClient = new GestionGmfHistoRoleClient();
            _gestionGmfSyntheseAbn = new GestionGmfSyntheseAbn();
            _gestionGmfNotification = new GestionGmfNotification();

            _gestionHistoRoleClient.DeleteByUserAndContrat(abn.Usr, abn.IdBase);
            _gestionPointsDeComptage.DeleteByUserAndContrat(abn.Usr, abn.IdBase);
            _gestionAbonnement.DeleteByUserAndContrat(abn.Usr, abn.IdBase);
            _gestionFacture.DeleteByUserAndContrat(abn.Usr, abn.IdBase);
            _gestionHistoReclamation.DeleteByUser(abn.Usr);

            _gestionHistoRoleClient.CreateMany(_gestionGmfHistoRoleClient.ListHistoRoleClientByUserDepuisGmf(abn.Usr, abn.IdBase));
            SyntheseAbn syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlByUserDepuisGmf(abn.Usr, abn.IdBase);
            _gestionPointsDeComptage.CreateMany(syntheseAbn.ListPointsDeComptage);
            _gestionAbonnement.CreateMany(syntheseAbn.ListAbonnement);
            _gestionFacture.CreateMany(_gestionGmfFacture.ListHistoFacturesByUserDepuisGmf(abn.Usr, abn.IdBase));
            _gestionHistoReclamation.CreateMany(_gestionGmfHistoReclamation.ListReclamationByUserDepuisGmf(abn.Usr, null));
            ProcessAndUpsertSicNotifications(_gestionGmfNotification.ListNotificationsByUserDepuisGmf(abn.Usr, null));

        }

        public void PremiereSynchronisationByUser(string usr)
        {
            _gestionAbonnement = new GestionAbonnement(_repository);
            _gestionFacture = new GestionFacture(_repository);
            _gestionHistoReclamation = new GestionHistoReclamation(_repository);
            _gestionHistoRoleClient = new GestionHistoRoleClient(_repository);
            _gestionPointsDeComptage = new GestionPointsDeComptage(_repository);
            _gestionNotification = new GestionNotification(_repository);

            _gestionGmfFacture = new GestionGmfFacture();
            _gestionGmfHistoReclamation = new GestionGmfHistoReclamation();
            _gestionGmfHistoRoleClient = new GestionGmfHistoRoleClient();
            _gestionGmfSyntheseAbn = new GestionGmfSyntheseAbn();
            _gestionGmfNotification = new GestionGmfNotification();

            _gestionHistoRoleClient.DeleteByUser(usr);
            _gestionPointsDeComptage.DeleteByUser(usr);
            _gestionAbonnement.DeleteByUser(usr);
            _gestionFacture.DeleteByUser(usr);
            _gestionHistoReclamation.DeleteByUser(usr);

            List<HistoRoleClient> listHRC = _gestionGmfHistoRoleClient.ListHistoRoleClientByUserDepuisGmf(usr, null);
            listHRC.ForEach(h => h.EstPurementOnas = "1");
            _gestionHistoRoleClient.CreateMany(listHRC);
            SyntheseAbn syntheseAbn = _gestionGmfSyntheseAbn.ListAbnEtPdlByUserDepuisGmf(usr, null);
            _gestionPointsDeComptage.CreateMany(syntheseAbn.ListPointsDeComptage);
            _gestionAbonnement.CreateMany(syntheseAbn.ListAbonnement);
            _gestionFacture.CreateMany(_gestionGmfFacture.ListHistoFacturesByUserDepuisGmf(usr, null));
            _gestionFacture.CreateMany(_gestionGmfFacture.ListImpayeesByUserDepuisGmf(usr, null));
            _gestionHistoReclamation.CreateMany(_gestionGmfHistoReclamation.ListReclamationByUserDepuisGmf(usr, null));
            ProcessAndUpsertSicNotifications(_gestionGmfNotification.ListNotificationsByUserDepuisGmf(usr, null));
        }

        private void ProcessAndUpsertSicNotifications(List<Notification> listNotif)
        {
            if (listNotif == null || listNotif.Count == 0) return;

            string usr = listNotif[0].Usr;
            if (string.IsNullOrEmpty(usr)) return;

            // 1. Snapshot read states
            var readStates = _gestionNotification.GetSicReadStates(usr);

            // 2. Delete user's SIC notifications
            _gestionNotification.DeleteSicNotificationsByUser(usr);

            var notificationsToInsert = new List<Notification>();

            foreach (var sicNotif in listNotif)
            {
                if (sicNotif.SourceType != "SIC")
                {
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
        }

        private Notification BuildQuoteNotification(Notification sicNotification)
        {
            if (string.IsNullOrEmpty(sicNotification.NumeroPrestationSic))
            {
                return null;
            }

            var filter = Builders<ObjetMetier.Branchement.Branchement>.Filter.And(
                Builders<ObjetMetier.Branchement.Branchement>.Filter.Eq(b => b.NumeroPrestationSic, sicNotification.NumeroPrestationSic),
                Builders<ObjetMetier.Branchement.Branchement>.Filter.Eq(b => b.Usr, sicNotification.Usr)
            );

            var branchement = _repository.branchements.Find(filter).FirstOrDefault();
            if (branchement == null)
            {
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
            return null;
        }

        private Notification BuildPaymentNotification(Notification sicNotification)
        {
            return null;
        }

        private Notification BuildWorkNotification(Notification sicNotification)
        {
            return null;
        }
    }
}