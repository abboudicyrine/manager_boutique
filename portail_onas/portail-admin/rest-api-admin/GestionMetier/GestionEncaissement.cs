using ObjetMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.Text;
using GMF.GestionMetierGmf;
using IGestionMetier;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionEncaissement : IGestionEncaissement
    {
        private readonly MongoRepository _repository = null;
        private IGestionFacture _gestionFacture;
        private IConfiguration _configuration;
        IGestionAdminTrace<Encaissement> _gestionAdminTraceEncaissement;

        public GestionEncaissement(MongoRepository repository)
        {
            _repository = repository;

        }

        public void CreateForListFacture(Encaissement encaissement)
        {

            encaissement.DateEnc = DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString();
            _repository.encaissements.InsertOne(encaissement);

        }

        public string GetMontantEncaissementByRefe(string reference)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(reference));
            return _repository.encaissements.Find(filter).FirstOrDefault().Montant;
        }

        public bool UpdateEncaissement(string reference, string reponseSps, string autorisation)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(reference));
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return false;

            try
            {
                GestionGmfEncaissement gestionGmfEncaissement = new GestionGmfEncaissement();
                gestionGmfEncaissement.AddEncaissement(enc);
            }
            catch (Exception) { }

            var update = Builders<Encaissement>.Update
                .Set(x => x.ReponseSps, reponseSps)
                .Set(x => x.Autorisation, autorisation)
                .Set(x => x.IdBase, enc.IdBase);
            _repository.encaissements.UpdateOne(filter, update);
            return true;
        }

        public bool UpdateReponseSps(string reference, string reponseSps)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(reference));
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return false;
            var update = Builders<Encaissement>.Update
                .Set(x => x.ReponseSps, reponseSps);
            _repository.encaissements.UpdateOne(filter, update);
            return true;
        }

        public Encaissement GetWithListFacture(string id)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(id));
            Encaissement encaissement = _repository.encaissements.Find(filter).FirstOrDefault();
            _gestionFacture = new GestionFacture(_repository);
            encaissement.ListFact = _gestionFacture.ListByEncaissement(id);
            return encaissement;
        }

        public Encaissement GetById(string id)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(id));
            return _repository.encaissements.Find(filter).SingleOrDefault();
        }

        public bool IntegrerEncaissement(string encaissement)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(encaissement));
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return false;

            try
            {
                GestionGmfEncaissement gestionGmfEncaissement = new GestionGmfEncaissement();
                gestionGmfEncaissement.AddEncaissement(enc);
            }
            catch (Exception) { }
            return true;
        }

        public bool ValidateEncaissement(string idString, string approvalCode, ResponseOrderStatus orderStatus)
        {
            _gestionFacture = new GestionFacture(_repository);
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Environment.CurrentDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(idString));
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return false;
            if (String.IsNullOrEmpty(approvalCode))
                return false;
            if (!string.IsNullOrEmpty(enc.IdBase))
            {
                return true;
            }
            String synchEnc = _configuration["Synchro:Encaissement"];
            if (synchEnc == "1")
            {
                try
                {
                    GestionGmfEncaissement gestionGmfEncaissement = new GestionGmfEncaissement();
                    enc.Autorisation = approvalCode;
                    gestionGmfEncaissement.AddEncaissement(enc);
                    if (!string.IsNullOrEmpty(enc.IdBase))
                    {
                        var update = Builders<Encaissement>.Update
                                                .Set(x => x.EtatSync, "1")
                                                .Set(x => x.Etat, "1")
                                                .Set(x => x.Autorisation, approvalCode)
                                                .Set(x => x.IdBase, enc.IdBase);
                        _repository.encaissements.UpdateOne(filter, update);
                    }
                    else
                    {
                        var update = Builders<Encaissement>.Update
                                               .Set(x => x.Etat, "1")
                                               .Set(x => x.Autorisation, approvalCode);
                        _repository.encaissements.UpdateOne(filter, update);
                        throw new Exception(enc.MessageErreur);
                    }

                }
                catch (Exception ex)
                {
                    var update = Builders<Encaissement>.Update
                   .Set(x => x.Etat, "1")
                   .Set(x => x.Autorisation, orderStatus.approvalCode)
                   .Set(x => x.OrderStatus, orderStatus);
                    _repository.encaissements.UpdateOne(filter, update);
                    throw ex;
                }
            }
            else
            {
                var update = Builders<Encaissement>.Update
                    .Set(x => x.Etat, "1")
                    .Set(x => x.Autorisation, orderStatus.approvalCode)
                    .Set(x => x.OrderStatus, orderStatus);
                _repository.encaissements.UpdateOne(filter, update);
            }

            string[] listFactArray = enc.ListFacture.Split(";");
            for (int i = 0; i < listFactArray.Length; i++)
            {
                if (!string.IsNullOrEmpty(listFactArray[i]))
                {
                    _gestionFacture.UpdatePaiement(listFactArray[i], enc.Id.ToString(), enc.Usr);
                }
            }

            return true;
        }

        public bool RejectEncaissement(string idString, ResponseOrderStatus orderStatus)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(idString));
            var update = Builders<Encaissement>.Update
                .Set(x => x.Etat, "-1")
                .Set(x => x.OrderStatus, orderStatus);
            _repository.encaissements.UpdateOne(filter, update);
            return true;
        }

        public bool UpdateExternalOrderId(Encaissement encaissement)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(encaissement.IdString));
            var update = Builders<Encaissement>.Update
                .Set(x => x.ExternalOrderId, encaissement.ExternalOrderId);
            _repository.encaissements.UpdateOne(filter, update);
            return true;
        }

        public void UdpdateSynch(Encaissement enc)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", enc.Id);
            var update = Builders<Encaissement>.Update
                .Set(x => x.EtatSync, "1")
                .Set(x => x.IdBase, enc.IdBase);
            _repository.encaissements.UpdateOne(filter, update);
        }

        private void CorrigeEtatSynchro()
        {
            var filter = Builders<Encaissement>.Filter.Eq("IdBase", "null")
            & Builders<Encaissement>.Filter.Eq("EtatSync", "1");
            var update = Builders<Encaissement>.Update
                .Set(x => x.EtatSync, "0");
            _repository.encaissements.UpdateMany(filter, update);
        }

        public List<Encaissement> ListASynchroniser()
        {
            CorrigeEtatSynchro();
            var filter = (Builders<Encaissement>.Filter.Eq("EtatSync", "0") &
                Builders<Encaissement>.Filter.Eq("Etat", "1"));
            return _repository.encaissements.Find(filter).ToList();
        }

        public List<Encaissement> ListByUserASynchroniser(string login)
        {
            CorrigeEtatSynchro();
            var filter = (Builders<Encaissement>.Filter.Eq("EtatSync", "0") &
                Builders<Encaissement>.Filter.Eq("Etat", "1") &
                Builders<Encaissement>.Filter.Eq("Usr", login)
                );
            return _repository.encaissements.Find(filter).ToList();
        }

        public long GetCountEncPtt()
        {
            var filter = Builders<Encaissement>.Filter.Eq("Type", "PTT");
            return _repository.encaissements.Find(filter).CountDocuments();
        }

        public Encaissement GetByIdForPtt(string idForPtt)
        {
            var filter = Builders<Encaissement>.Filter.Eq("IdForPtt", idForPtt);
            Encaissement enc = _repository.encaissements.Find(filter).ToList()[0];
            enc.IdString = enc.Id.ToString();
            return enc;
        }

        public Encaissement ValidateEncaissementForPtt(string objectId, string idForPtt, string authId)
        {
            _gestionFacture = new GestionFacture(_repository);
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Environment.CurrentDirectory)
                .AddJsonFile("appsettings.json")
                .Build();
            FilterDefinition<Encaissement> filter = null;
            if (!string.IsNullOrEmpty(idForPtt))
                filter = Builders<Encaissement>.Filter.Eq("IdForPtt", idForPtt);
            else
                filter = Builders<Encaissement>.Filter.Eq("_id", new ObjectId(objectId));
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return null;
            enc.IdString = enc.Id.ToString();
            String synchEnc = _configuration["Synchro:Encaissement"];
            if (synchEnc == "1")
            {
                try
                {
                    enc.ExternalOrderId = authId;
                    GestionGmfEncaissement gestionGmfEncaissement = new GestionGmfEncaissement();
                    gestionGmfEncaissement.AddEncaissement(enc);
                    var update = Builders<Encaissement>.Update
                        .Set(x => x.EtatSync, "1")
                        .Set(x => x.Etat, "1")
                        .Set(x => x.ExternalOrderId, authId)
                        .Set(x => x.IdBase, enc.IdBase);
                    _repository.encaissements.UpdateOne(filter, update);
                }
                catch (Exception) { }
            }
            else
            {
                var update = Builders<Encaissement>.Update
                    .Set(x => x.Etat, "1")
                    .Set(x => x.ExternalOrderId, authId);
                _repository.encaissements.UpdateOne(filter, update);
            }

            string[] listFactArray = enc.ListFacture.Split(";");
            for (int i = 0; i < listFactArray.Length; i++)
            {
                if (!string.IsNullOrEmpty(listFactArray[i]))
                {
                    _gestionFacture.UpdatePaiement(listFactArray[i], enc.Id.ToString(), enc.Usr);
                }
            }
            return enc;
        }

        public bool UpdateErreurPttByIdPtt(string idForPtt, string htmlBodyError)
        {
            var filter = Builders<Encaissement>.Filter.Eq("IdForPtt", idForPtt);
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return false;
            var update = Builders<Encaissement>.Update
                .Set(x => x.ErreurPtt, htmlBodyError);
            _repository.encaissements.UpdateOne(filter, update);
            return true;
        }

        public bool UpdateResponsePttByIdPtt(string idForPtt, string htmlBodyResponse)
        {
            var filter = Builders<Encaissement>.Filter.Eq("IdForPtt", idForPtt);
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return false;
            var update = Builders<Encaissement>.Update
                .Set(x => x.ResponsePtt, htmlBodyResponse);
            _repository.encaissements.UpdateOne(filter, update);
            return true;
        }

        public List<Encaissement> GetEncaissementsBysearch(ChercherPaiement chercherPaiement)
        {
            List<Encaissement> ListEnc = new List<Encaissement>();
            FilterDefinition<Encaissement> filterUsr = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterEtat = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterEtatSync = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterType = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterDateMin = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterDateMax = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterMontant = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterContrat = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterNumAuth = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterIdPaiement = FilterDefinition<Encaissement>.Empty;

            try
            {
                if (chercherPaiement.DateMinEncForFiltre != null)
                {
                    filterDateMin = Builders<Encaissement>.Filter.Gte("DateEncDate", chercherPaiement.DateMinEncForFiltre.Value);
                }
                if (chercherPaiement.DateMaxEncForFiltre != null)
                {
                    filterDateMax = Builders<Encaissement>.Filter.Lte("DateEncDate", chercherPaiement.DateMaxEncForFiltre.Value);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.Usr))
                {
                    filterUsr = Builders<Encaissement>.Filter.Eq("Usr", chercherPaiement.UsrForFilter);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.Etat) && chercherPaiement.Etat != "2")
                {
                    filterEtat = Builders<Encaissement>.Filter.Eq("Etat", chercherPaiement.Etat);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.EtatSync) && chercherPaiement.EtatSync != "2")
                {
                    filterEtatSync = Builders<Encaissement>.Filter.Eq("EtatSync", chercherPaiement.EtatSync);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.type) && chercherPaiement.type != "Tous")
                {
                    filterType = Builders<Encaissement>.Filter.Eq("Type", chercherPaiement.type);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.Contrat))
                {
                    filterUsr = Builders<Encaissement>.Filter.Eq("ListFactureEncaissee.Contrat", chercherPaiement.Contrat);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.NumAuth))
                {
                    filterUsr = (Builders<Encaissement>.Filter.Eq("Autorisation", chercherPaiement.NumAuth)
                    & Builders<Encaissement>.Filter.Eq("Type", "SMT"))
                    | (Builders<Encaissement>.Filter.Eq("ExternalOrderId", chercherPaiement.NumAuth)
                    & Builders<Encaissement>.Filter.Eq("Type", "PTT"));
                }
                if (!string.IsNullOrEmpty(chercherPaiement.MontantForFilter))
                {
                    filterUsr = Builders<Encaissement>.Filter.Eq("Montant", chercherPaiement.MontantForFilter);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.IdPaiement))
                {
                    filterIdPaiement = (Builders<Encaissement>.Filter.Eq("ExternalOrderId", chercherPaiement.IdPaiement)
                    & Builders<Encaissement>.Filter.Eq("Type", "SMT"))
                    | (Builders<Encaissement>.Filter.Eq("IdForPtt", chercherPaiement.IdPaiement)
                    & Builders<Encaissement>.Filter.Eq("Type", "PTT"));
                }

                ListEnc = _repository.encaissements.Aggregate().AppendStage<Encaissement>
                    ("{$addFields: {'DateEncDate': {'$dateFromString': {'dateString': '$DateEnc','format': '%d/%m/%Y %H:%M'} }}}")
                    .Match(filterUsr)
                    .Match(filterEtat)
                    .Match(filterEtatSync)
                    .Match(filterType)
                    .Match(filterDateMin)
                    .Match(filterDateMax)
                    .Match(filterMontant)
                    .Match(filterContrat)
                    .Match(filterNumAuth)
                    .Match(filterIdPaiement)
                    .ToList();
                ListEnc.ForEach(e =>
                {
                    e.ResponsePtt = "";
                    e.ErreurPtt = "";
                    e.OrderStatus = null;
                    e.ListFactureEncaissee = null;
                });
                return ListEnc;
            }
            catch (Exception ex)
            {
                throw ex;
            }

        }

        public List<Encaissement> GetEncaissementsNotConfirm(ChercherPaiement chercherPaiement)
        {
            List<Encaissement> ListEnc = new List<Encaissement>();
            FilterDefinition<Encaissement> filterUsr = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterContrat = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterDateEnc = FilterDefinition<Encaissement>.Empty;
            FilterDefinition<Encaissement> filterEtat = FilterDefinition<Encaissement>.Empty;

            try
            {

                if (chercherPaiement.DateMinEnc != null)
                {
                    filterDateEnc = Builders<Encaissement>.Filter.Eq("DateEncDate", chercherPaiement.DateMinEncForFiltre.Value);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.Usr))
                {
                    filterUsr = Builders<Encaissement>.Filter.Eq("Usr", chercherPaiement.UsrForFilter);
                }
                if (!string.IsNullOrEmpty(chercherPaiement.Contrat))
                {
                    filterContrat = Builders<Encaissement>.Filter.Eq("ListFactureEncaissee.Contrat", chercherPaiement.Contrat);
                }
                filterEtat = Builders<Encaissement>.Filter.Eq("Etat", "0");

                ListEnc = _repository.encaissements.Aggregate().AppendStage<Encaissement>
                 ("{$addFields: {'DateEncDate': {'$dateFromString': {'dateString': '$DateEnc','format': '%d/%m/%Y %H:%M'} }}}")
                 .Match(filterUsr)
                 .Match(filterContrat)
                 .Match(filterDateEnc)
                 .Match(filterEtat)
                 .ToList();
                ListEnc.ForEach(e =>
                {
                    e.ResponsePtt = "";
                    e.ErreurPtt = "";
                    e.OrderStatus = null;
                    e.IdString = e.Id.ToString();
                });

                return ListEnc;

            }
            catch (Exception ex)
            {
                throw ex;
            }
        }

        public Encaissement ConfirmerPaiement(InitPaiementTraced initPaiementTraced)
        {
            try
            {
                _gestionAdminTraceEncaissement = new GestionAdminTrace<Encaissement>(_repository);
                Encaissement encBefore = initPaiementTraced.encaissement;

                if (encBefore == null)
                {
                    return null;
                }
                else
                {
                    if (encBefore.Type == "SMT")
                    {
                        try
                        {
                            bool retour = ValidateEncaissement(encBefore.IdString, encBefore.Autorisation, null);
                            if (!retour)
                            {
                                throw new Exception("Problème lors de la validation de l'encaissement");
                            }
                        }
                        catch (Exception ex)
                        {
                            //TODO : Faire apparettre le message d'erreur
                        }

                    }
                    else
                    {
                        ValidateEncaissementForPtt(encBefore.IdString, null, encBefore.Autorisation);
                    }

                    Encaissement encAfter = GetById(encBefore.IdString);

                    AdminTrace adminTrace = new AdminTrace
                    {
                        Admin = initPaiementTraced.administrateur.Login,
                        DateAction = DateTime.Now.ToString(),
                        Domaine = DomaineEnum.Paiement.ToString(),
                        LibelleAction = ActionEnum.ConfirmerPaiement.ToString(),
                        IdAction = ((int)ActionEnum.ConfirmerPaiement).ToString()
                    };

                    _gestionAdminTraceEncaissement.Insert(adminTrace, encBefore, encAfter);
                    return encAfter;
                }
            }
            catch (Exception ex)
            {
                throw ex;
            }
        }
    }
}