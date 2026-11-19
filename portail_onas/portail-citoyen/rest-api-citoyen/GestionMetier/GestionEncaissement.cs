using ObjetMetier.PaiementDevis;
﻿using System;
using System.Collections.Generic;
using System.Globalization;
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

        public GestionEncaissement(MongoRepository repository)
        {
            _repository = repository;

        }
        public GestionEncaissement(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }

        public void CreateForListFacture(Encaissement encaissement)
        {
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

        public Encaissement GetWithListFacture(string id, string user)
        {
            var filter = Builders<Encaissement>.Filter.Eq("_id", ObjectId.Parse(id)) &
            Builders<Encaissement>.Filter.Eq("Usr", user);
            Encaissement encaissement = _repository.encaissements.Find(filter).FirstOrDefault();
            return encaissement;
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

        public bool ValidateEncaissement(string idString, ResponseOrderStatus orderStatus)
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
            if (orderStatus == null || String.IsNullOrEmpty(orderStatus.approvalCode))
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
                    enc.Autorisation = orderStatus.approvalCode;
                    gestionGmfEncaissement.AddEncaissement(enc);
                    if (!string.IsNullOrEmpty(enc.IdBase))
                    {
                        var update = Builders<Encaissement>.Update
                                                .Set(x => x.EtatSync, "1")
                                                .Set(x => x.Etat, "1")
                                                .Set(x => x.Autorisation, orderStatus.approvalCode)
                                                .Set(x => x.OrderStatus, orderStatus)
                                                .Set(x => x.IdBase, enc.IdBase);
                        _repository.encaissements.UpdateOne(filter, update);
                    }
                    else
                    {
                        var update = Builders<Encaissement>.Update
                                               .Set(x => x.Etat, "1")
                                               .Set(x => x.Autorisation, orderStatus.approvalCode)
                                               .Set(x => x.OrderStatus, orderStatus);
                        _repository.encaissements.UpdateOne(filter, update);
                    }

                }
                catch (Exception)
                {
                    var update = Builders<Encaissement>.Update
                   .Set(x => x.Etat, "1")
                   .Set(x => x.Autorisation, orderStatus.approvalCode)
                   .Set(x => x.OrderStatus, orderStatus);
                    _repository.encaissements.UpdateOne(filter, update);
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

        public List<Encaissement> ListASynchroniser()
        {
            var filter = (Builders<Encaissement>.Filter.Eq("EtatSync", "0") &
                Builders<Encaissement>.Filter.Eq("Etat", "1"));
            return _repository.encaissements.Find(filter).ToList();
        }

        public long GetCountEncPtt()
        {
            var filter = Builders<Encaissement>.Filter.Eq("Type", "PTT");
            return _repository.encaissements.Find(filter).CountDocuments();
        }

        public long GetCountEncPttByUsr(string usr)
        {
            var filter = Builders<Encaissement>.Filter.Eq("Type", "PTT")
            & Builders<Encaissement>.Filter.Eq("Usr", usr);
            return _repository.encaissements.Find(filter).CountDocuments();
        }

        public Encaissement GetByIdForPtt(string idForPtt)
        {
            var filter = Builders<Encaissement>.Filter.Eq("IdForPtt", idForPtt);
            Encaissement enc = _repository.encaissements.Find(filter).ToList()[0];
            enc.IdString = enc.Id.ToString();
            return enc;
        }

        public Encaissement ValidateEncaissementForPtt(string idForPtt, string authId)
        {
            _gestionFacture = new GestionFacture(_repository);
            _configuration = new ConfigurationBuilder()
                .SetBasePath(Environment.CurrentDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

            var filter = Builders<Encaissement>.Filter.Eq("IdForPtt", idForPtt);
            var enc = _repository.encaissements.Find(filter).FirstOrDefault();
            if (enc == null)
                return null;
            enc.IdString = enc.Id.ToString();
            if (!string.IsNullOrEmpty(enc.IdBase))
            {
                return enc;
            }
            String synchEnc = _configuration["Synchro:Encaissement"];
            if (synchEnc == "1")
            {
                try
                {
                    enc.ExternalOrderId = authId;
                    enc.Autorisation = authId;
                    GestionGmfEncaissement gestionGmfEncaissement = new GestionGmfEncaissement();
                    gestionGmfEncaissement.AddEncaissement(enc);
                    if (!string.IsNullOrEmpty(enc.IdBase))
                    {
                        var update = Builders<Encaissement>.Update
                                                .Set(x => x.EtatSync, "1")
                                                .Set(x => x.Etat, "1")
                                                .Set(x => x.Autorisation, authId)
                                                .Set(x => x.ExternalOrderId, authId)
                                                .Set(x => x.IdBase, enc.IdBase);
                        _repository.encaissements.UpdateOne(filter, update);
                    }
                    else
                    {
                        var update = Builders<Encaissement>.Update
                                                .Set(x => x.Etat, "1")
                                                .Set(x => x.Autorisation, authId)
                                                .Set(x => x.ExternalOrderId, authId);
                        _repository.encaissements.UpdateOne(filter, update);
                    }

                }
                catch (Exception) { }
            }
            else
            {
                var update = Builders<Encaissement>.Update
                    .Set(x => x.Etat, "1")
                    .Set(x => x.Autorisation, authId)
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
                .Set(x => x.ErreurPtt, htmlBodyError)
                .Set(x => x.Etat, "-1");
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

        public bool PrepareEncaissement(Encaissement encaissement)
        {
            _gestionFacture = new GestionFacture(_repository);
            encaissement.Etat = "0";
            encaissement.EtatSync = "0";
            encaissement.IdBase = null;
            encaissement.Autorisation = null;
            encaissement.ReponseSps = null;
            encaissement.ResponsePtt = null;
            encaissement.ErreurPtt = null;
            encaissement.ExternalOrderId = null;
            if (encaissement.Type == "SMT")
            {
                encaissement.IdForPtt = null;
            }
            encaissement.OrderStatus = null;
            encaissement.DateEnc = DateTime.Now.ToShortDateString() + " " + DateTime.Now.ToShortTimeString();

            string vListfact = "";
            string vListNetApayer = "";
            double vMontant = 0;
            Facture impayee = null;

            foreach (var fact in encaissement.ListFactureEncaissee)
            {
                impayee = _gestionFacture.GetByIdbaseAndUser(fact.idBase, encaissement.Usr);
                if (impayee == null)
                {
                    throw new Exception("Facture avec IdBase=" + fact.idBase + "n'appartient pas à l'utilisateur courant");
                }
                fact.Contrat = impayee.Contrat;
                fact.Mnt = impayee.NetAPayer.ToString();
                fact.Periode = impayee.Train;
                fact.Reference = impayee.Reference;
                vListfact = vListfact + impayee.IdBase + ";";
                vListNetApayer = vListNetApayer + impayee.MntRST + ";";
                vMontant = vMontant + impayee.NetAPayer;
            }

            if (!encaissement.ListFacture.Equals(vListfact))
            {
                throw new Exception("La liste des IdBase des factures n'est pas cohérente avec celle des factures envoyée");
            }

            if (!encaissement.ListNetAPayer.Equals(vListNetApayer))
            {
                throw new Exception("La liste des NetAPayer des factures n'est pas cohérente avec celle des factures envoyée");
            }
            double montantEnvoye = Double.Parse(encaissement.Montant, CultureInfo.GetCultureInfo("fr"));
            double vMontantCalc = Math.Round(vMontant, 3);
            if (montantEnvoye != vMontantCalc)
            {
                throw new Exception("La Total à payé (" + vMontant + "n'est pas cohérent avec celui envoyé (" + montantEnvoye + ")");
            }

            return true;
        }

        public void TmpIntegrerForPTT()
        {
            List<tmpencptt> listTmpEnc = _repository.tmpencptts.Find(_ => true).ToList();
            foreach (tmpencptt tmpenc in listTmpEnc)
            {
                if (tmpenc.Etat == "0")
                {
                    string idForPtt = tmpenc.Transact.PadLeft(20, '0');
                    var filter = Builders<Encaissement>.Filter.Eq("IdForPtt", idForPtt);
                    Encaissement enc = _repository.encaissements.Find(filter).FirstOrDefault();
                    if (enc != null)
                    {
                        if (enc.Etat != "1" && enc.EtatSync != "1")
                        {
                            ValidateEncaissementForPtt(idForPtt, tmpenc.Autorisation);
                            var filter2 = Builders<tmpencptt>.Filter.Eq("Transact", tmpenc.Transact);
                            var update = Builders<tmpencptt>.Update
                                .Set(x => x.Etat, "1");
                            _repository.tmpencptts.UpdateOne(filter2, update);
                            Console.WriteLine("OK : " + idForPtt);
                        }
                    }
                }
            }
        }
    }
}