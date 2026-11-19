using ObjetMetier.Notifications;
using ObjetMetier.PaiementDevis;
using System;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace ObjetMetier
{
    using ObjetMetier.Synchronisation;
    public class MongoRepository
    {
        private readonly IMongoDatabase _database;
        private IMongoClient _client = null;

        public IMongoClient Client
        {
            get
            {
                return _client;
            }
        }

        protected MongoRepository() { }

        public MongoRepository(IOptions<Settings> settings)
        {
            try
            {
                var client = new MongoClient(new MongoClientSettings
                {
                    Server = MongoServerAddress.Parse(settings.Value.Server),
                    Credential = MongoCredential.CreateCredential(settings.Value.Database, settings.Value.User, settings.Value.Password),
                });
                if (client != null)
                {
                    _database = client.GetDatabase(settings.Value.Database);
                    CreateIndexes();
                }
            }
            catch (Exception ex)
            {
                throw new Exception("Can not access to MongoDb server.", ex);
            }
        }

        public MongoRepository(string server, string db, string user, string password)
        {
            try
            {
                var client = new MongoClient(new MongoClientSettings
                {
                    Server = MongoServerAddress.Parse(server),
                    Credential = MongoCredential.CreateCredential(db, user, password),
                });
                if (client != null)
                {
                    _database = client.GetDatabase(db);
                    CreateIndexes();
                }
            }
            catch (Exception ex)
            {

                throw new Exception("Can not access to MongoDb server.", ex);
            }

        }

        private void CreateIndexes()
        {
            try
            {
                var notifCollection = _database.GetCollection<Notification>("notifications");

                // 1. Compound Index: Usr + SourceType + IsRead
                var usrSourceTypeIsReadIndexModel = new CreateIndexModel<Notification>(
                    Builders<Notification>.IndexKeys
                        .Ascending(x => x.Usr)
                        .Ascending(x => x.SourceType)
                        .Ascending(x => x.IsRead),
                    new CreateIndexOptions { Name = "idx_notif_usr_source_isread" }
                );
                notifCollection.Indexes.CreateOne(usrSourceTypeIsReadIndexModel);

                // 2. Compound Index: Usr + SourceType + CreatedAt
                var usrSourceTypeCreatedAtIndexModel = new CreateIndexModel<Notification>(
                    Builders<Notification>.IndexKeys
                        .Ascending(x => x.Usr)
                        .Ascending(x => x.SourceType)
                        .Descending(x => x.CreatedAt),
                    new CreateIndexOptions { Name = "idx_notif_usr_source_createdat" }
                );
                notifCollection.Indexes.CreateOne(usrSourceTypeCreatedAtIndexModel);

                // 3. Index: DemandeId
                var demandeIdIndexModel = new CreateIndexModel<Notification>(
                    Builders<Notification>.IndexKeys
                        .Ascending(x => x.DemandeId),
                    new CreateIndexOptions { Name = "idx_notif_demandeid" }
                );
                notifCollection.Indexes.CreateOne(demandeIdIndexModel);

                // 4. Index: EventType
                var eventTypeIndexModel = new CreateIndexModel<Notification>(
                    Builders<Notification>.IndexKeys
                        .Ascending(x => x.EventType),
                    new CreateIndexOptions { Name = "idx_notif_eventtype" }
                );
                notifCollection.Indexes.CreateOne(eventTypeIndexModel);

                // PaymentTransaction Indexes
                var paymentCollection = _database.GetCollection<PaymentTransaction>("payment_transactions");
                
                paymentCollection.Indexes.CreateOne(new CreateIndexModel<PaymentTransaction>(
                    Builders<PaymentTransaction>.IndexKeys.Ascending(x => x.DemandeId),
                    new CreateIndexOptions { Name = "idx_payment_demandeid" }
                ));

                paymentCollection.Indexes.CreateOne(new CreateIndexModel<PaymentTransaction>(
                    Builders<PaymentTransaction>.IndexKeys.Ascending(x => x.UserLogin),
                    new CreateIndexOptions { Name = "idx_payment_userlogin" }
                ));

                paymentCollection.Indexes.CreateOne(new CreateIndexModel<PaymentTransaction>(
                    Builders<PaymentTransaction>.IndexKeys.Ascending(x => x.ExternalTransactionId),
                    new CreateIndexOptions 
                    { 
                        Name = "idx_payment_ext_tx_id", 
                        Unique = true,
                        Sparse = true 
                    }
                ));

                paymentCollection.Indexes.CreateOne(new CreateIndexModel<PaymentTransaction>(
                    Builders<PaymentTransaction>.IndexKeys
                        .Ascending(x => x.Status)
                        .Descending(x => x.CreatedAtUtc),
                    new CreateIndexOptions { Name = "idx_payment_status_createdat" }
                ));

                paymentCollection.Indexes.CreateOne(new CreateIndexModel<PaymentTransaction>(
                    Builders<PaymentTransaction>.IndexKeys.Ascending(x => x.NumeroDemande),
                    new CreateIndexOptions { Name = "idx_payment_numerodemande" }
                ));

                paymentCollection.Indexes.CreateOne(new CreateIndexModel<PaymentTransaction>(
                    Builders<PaymentTransaction>.IndexKeys
                        .Ascending(x => x.IsProcessedByAdmin)
                        .Descending(x => x.CreatedAtUtc),
                    new CreateIndexOptions { Name = "idx_payment_admin_processed_createdat" }
                ));

                // CommunicationThread Indexes
                var threadCollection = _database.GetCollection<ObjetMetier.Communication.CommunicationThread>("communication_threads");
                threadCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationThread>(
                    Builders<ObjetMetier.Communication.CommunicationThread>.IndexKeys.Ascending(x => x.CitizenLogin),
                    new CreateIndexOptions { Name = "idx_comm_thread_citizenlogin" }
                ));
                threadCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationThread>(
                    Builders<ObjetMetier.Communication.CommunicationThread>.IndexKeys.Ascending(x => x.TargetReference),
                    new CreateIndexOptions { Name = "idx_comm_thread_targetref" }
                ));
                threadCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationThread>(
                    Builders<ObjetMetier.Communication.CommunicationThread>.IndexKeys.Ascending(x => x.TargetId),
                    new CreateIndexOptions { Name = "idx_comm_thread_targetid" }
                ));
                threadCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationThread>(
                    Builders<ObjetMetier.Communication.CommunicationThread>.IndexKeys.Ascending(x => x.Status),
                    new CreateIndexOptions { Name = "idx_comm_thread_status" }
                ));
                threadCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationThread>(
                    Builders<ObjetMetier.Communication.CommunicationThread>.IndexKeys.Ascending(x => x.Type),
                    new CreateIndexOptions { Name = "idx_comm_thread_type" }
                ));
                threadCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationThread>(
                    Builders<ObjetMetier.Communication.CommunicationThread>.IndexKeys.Descending(x => x.UpdatedAtUtc),
                    new CreateIndexOptions { Name = "idx_comm_thread_updatedat" }
                ));

                // CommunicationMessage Indexes
                var msgCollection = _database.GetCollection<ObjetMetier.Communication.CommunicationMessage>("communication_messages");
                msgCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationMessage>(
                    Builders<ObjetMetier.Communication.CommunicationMessage>.IndexKeys.Ascending(x => x.ThreadId),
                    new CreateIndexOptions { Name = "idx_comm_msg_threadid" }
                ));
                msgCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationMessage>(
                    Builders<ObjetMetier.Communication.CommunicationMessage>.IndexKeys.Ascending(x => x.CreatedAtUtc),
                    new CreateIndexOptions { Name = "idx_comm_msg_createdat" }
                ));
                msgCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Communication.CommunicationMessage>(
                    Builders<ObjetMetier.Communication.CommunicationMessage>.IndexKeys
                        .Ascending(x => x.ThreadId)
                        .Ascending(x => x.CreatedAtUtc),
                    new CreateIndexOptions { Name = "idx_comm_msg_thread_createdat" }
                ));

                // Document Indexes
                var docCollection = _database.GetCollection<ObjetMetier.Document.Document>("documents");
                docCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Document.Document>(
                    Builders<ObjetMetier.Document.Document>.IndexKeys.Ascending(x => x.EntityId),
                    new CreateIndexOptions { Name = "idx_doc_entityid" }
                ));
                docCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Document.Document>(
                    Builders<ObjetMetier.Document.Document>.IndexKeys.Ascending(x => x.CitizenId),
                    new CreateIndexOptions { Name = "idx_doc_citizenid" }
                ));

                // DocumentAudit Indexes
                var auditCollection = _database.GetCollection<ObjetMetier.Document.DocumentAudit>("document_audits");
                auditCollection.Indexes.CreateOne(new CreateIndexModel<ObjetMetier.Document.DocumentAudit>(
                    Builders<ObjetMetier.Document.DocumentAudit>.IndexKeys.Ascending(x => x.DocumentId),
                    new CreateIndexOptions { Name = "idx_doc_audit_docid" }
                ));

                // Devis (Quote) Indexes
                try
                {
                    var devisCollection = _database.GetCollection<Devis>("devis");
                    devisCollection.Indexes.CreateOne(new CreateIndexModel<Devis>(
                        Builders<Devis>.IndexKeys.Ascending(x => x.SicDevisId),
                        new CreateIndexOptions { Name = "idx_devis_sicdevisid", Unique = true, Sparse = true }
                    ));
                    devisCollection.Indexes.CreateOne(new CreateIndexModel<Devis>(
                        Builders<Devis>.IndexKeys.Ascending(x => x.NumeroPrestationSic),
                        new CreateIndexOptions { Name = "idx_devis_numeroprestationsic" }
                    ));
                    devisCollection.Indexes.CreateOne(new CreateIndexModel<Devis>(
                        Builders<Devis>.IndexKeys.Ascending(x => x.BranchementId),
                        new CreateIndexOptions { Name = "idx_devis_branchementid", Sparse = true }
                    ));
                    devisCollection.Indexes.CreateOne(new CreateIndexModel<Devis>(
                        Builders<Devis>.IndexKeys.Ascending(x => x.ReferenceDemande),
                        new CreateIndexOptions { Name = "idx_devis_referencedemande", Sparse = true }
                    ));
                    devisCollection.Indexes.CreateOne(new CreateIndexModel<Devis>(
                        Builders<Devis>.IndexKeys.Ascending(x => x.CitizenLogin),
                        new CreateIndexOptions { Name = "idx_devis_citizenlogin" }
                    ));
                }
                catch (Exception devisIdxEx)
                {
                    Console.WriteLine($"[MongoDB Index Error] Failed to create devis indexes: {devisIdxEx.Message}");
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[MongoDB Index Error] Failed to create indexes: {ex.Message}");
            }
        }

        public IMongoCollection<Abonnement> abonnements => _database.GetCollection<Abonnement>("abonnements");
        public IMongoCollection<Client> clients => _database.GetCollection<Client>("clients");
        public IMongoCollection<Compte> comptes => _database.GetCollection<Compte>("comptes");
        public IMongoCollection<Encaissement> encaissements => _database.GetCollection<Encaissement>("encaissements");
        public IMongoCollection<Facture> factures => _database.GetCollection<Facture>("factures");
        public IMongoCollection<HistoContactPdl> histocontactpdls => _database.GetCollection<HistoContactPdl>("histocontactpdls");
        public IMongoCollection<HistoRoleClient> historoleclients => _database.GetCollection<HistoRoleClient>("historoleclients");
        public IMongoCollection<PointsDeComptage> pointsdecomptages => _database.GetCollection<PointsDeComptage>("pointsdecomptages");
        public IMongoCollection<TypesPrestation> typesprestations => _database.GetCollection<TypesPrestation>("typesprestations");
        public IMongoCollection<Releve> releves => _database.GetCollection<Releve>("releves");
        public IMongoCollection<HistoReclamation> historeclamations => _database.GetCollection<HistoReclamation>("historeclamations");
        public virtual IMongoCollection<Utilisateur> utilisateurs => _database.GetCollection<Utilisateur>("utilisateurs");
        public IMongoCollection<Reclamation> reclamations => _database.GetCollection<Reclamation>("reclamations");
        public IMongoCollection<TypeSynchronisation> typeSynchronisations => _database.GetCollection<TypeSynchronisation>("typesynchronisations");
        public IMongoCollection<HistoSynchronisation> histoSynchronisations => _database.GetCollection<HistoSynchronisation>("histosynchronisations");
        public IMongoCollection<tmpencptt> tmpencptts => _database.GetCollection<tmpencptt>("tmpencptt");
        public virtual IMongoCollection<Administrateur> administrateur => _database.GetCollection<Administrateur>("administrateur");
        public virtual IMongoCollection<AdminTrace> adminTraces => _database.GetCollection<AdminTrace>("admintraces");
        public virtual IMongoCollection<Notification> notifications => _database.GetCollection<Notification>("notifications");
        public virtual IMongoCollection<ObjetMetier.Branchement.Branchement> branchements => _database.GetCollection<ObjetMetier.Branchement.Branchement>("branchements");
        public IMongoCollection<ObjetMetier.Branchement.TypeBranchement> typeBranchements => _database.GetCollection<ObjetMetier.Branchement.TypeBranchement>("typebranchements");
        public IMongoCollection<CodePostalArrondissement> codePostalArrondissements => _database.GetCollection<CodePostalArrondissement>("codepostalarrondissements");
        public virtual IMongoCollection<CodeArrondissement> codeArrondissements => _database.GetCollection<CodeArrondissement>("codeArrondissement");
        public virtual IMongoCollection<PaymentTransaction> paymentTransactions => _database.GetCollection<PaymentTransaction>("payment_transactions");
        public virtual IMongoCollection<PaymentFacilitySettings> paymentFacilitySettings => _database.GetCollection<PaymentFacilitySettings>("payment_facility_settings");
        public virtual IMongoCollection<ObjetMetier.Communication.CommunicationThread> communicationThreads => _database.GetCollection<ObjetMetier.Communication.CommunicationThread>("communication_threads");
        public virtual IMongoCollection<ObjetMetier.Communication.CommunicationMessage> communicationMessages => _database.GetCollection<ObjetMetier.Communication.CommunicationMessage>("communication_messages");
        public virtual IMongoCollection<ObjetMetier.Document.Document> documents => _database.GetCollection<ObjetMetier.Document.Document>("documents");
        public virtual IMongoCollection<ObjetMetier.Document.DocumentAudit> documentAudits => _database.GetCollection<ObjetMetier.Document.DocumentAudit>("document_audits");
        public virtual IMongoCollection<Devis> devis => _database.GetCollection<Devis>("devis");
    }
}