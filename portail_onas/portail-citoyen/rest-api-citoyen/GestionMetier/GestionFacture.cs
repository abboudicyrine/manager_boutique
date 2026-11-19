using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using MongoDB.Driver.Linq;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionFacture : IGestionFacture
    {
        private readonly MongoRepository _repository = null;
        public GestionFacture(MongoRepository repository)
        {
            _repository = repository;
        }
        public GestionFacture(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }

        public Facture GetByIdBase(string idBase)
        {
            var filter = Builders<Facture>.Filter.Eq("IdBase", idBase.ToString());
            return _repository.factures.Find(filter).FirstOrDefault();
        }

        public List<Facture> ListByPdl(string idPdl)
        {
            var filter = Builders<Facture>.Filter.Eq("IdPdl", idPdl);
            return _repository.factures.Find(filter).ToList();
        }

        public List<Facture> ListByAbn(string idAbn)
        {
            var filter = Builders<Facture>.Filter.Eq("IdAbn", idAbn);
            return _repository.factures.Find(filter).SortByDescending(f => f.Train).ToList();
        }

        public List<Facture> ListImpayeesByClient(string idClient)
        {
            var filter = (Builders<Facture>.Filter.Eq("IdPayeur", idClient) & Builders<Facture>.Filter.Eq("Impayee", "1"));
            return _repository.factures.Find(filter).SortBy(f => f.Annee).SortBy(f => f.Periode).ToList();
        }

        public IEnumerable<Facture> ListByPdlInterne(string idPdl)
        {
            var filter = Builders<Facture>.Filter.Eq("IdPdl", idPdl);
            return _repository.factures.Find(filter).ToEnumerable();
        }

        public int NbreImpayeesByClient(string idClient)
        {
            var filter = (Builders<Facture>.Filter.Eq("IdPayeur", idClient) & Builders<Facture>.Filter.Eq("Impayee", "1"));
            return _repository.factures.Find(filter).ToList().Count;
        }

        public List<Facture> ListImpayeesByUser(string login)
        {
            var filter = (Builders<Facture>.Filter.Eq("Usr", login) & Builders<Facture>.Filter.Eq("Impayee", "1"));
            return _repository.factures.Find(filter).SortBy(f => f.DateOff).SortBy(f => f.Reference).ToList();
        }

        public int NbreImpayeesByUtilisateur(string login)
        {
            var filter = (Builders<Facture>.Filter.Eq("Usr", login) & Builders<Facture>.Filter.Eq("Impayee", "1"));
            return _repository.factures.Find(filter).ToList().Count;
        }

        public void CreateMany(List<Facture> ListFacture)
        {
            if (ListFacture.Count > 0)
                _repository.factures.InsertMany(ListFacture);
        }

        public void DeleteAllHisto()
        {
            _repository.factures.DeleteMany(f => f.Impayee == "0");
        }

        public void DeleteAllImpayees()
        {
            _repository.factures.DeleteMany(f => f.Impayee == "1");
        }

        public bool UpdatePaiement(string idFact, string idEnc, string user)
        {
            var filter = (Builders<Facture>.Filter.Eq("IdBase", idFact) &
                Builders<Facture>.Filter.Eq("Usr", user));
            var factures = _repository.factures.Find(filter).ToList();
            if (factures == null || factures.Count == 0)
                return false;
            var update = Builders<Facture>.Update
                .Set(x => x.IdEnc, idEnc)
                .Set(x => x.MntRST, "0")
                .Set(x => x.Impayee, "0");

            _repository.factures.UpdateMany(filter, update);
            return true;
        }

        public bool UpdateImpayees(string idFact)
        {
            var filter = Builders<Facture>.Filter.Eq("IdBase", idFact);
            var fact = _repository.factures.Find(filter).First();
            if (fact == null)
                return false;
            var update = Builders<Facture>.Update
                .Set(x => x.MntRST, "0")
                .Set(x => x.Impayee, "0");

            _repository.factures.UpdateOne(filter, update);
            return true;
        }

        public bool UpdateImpayeesSelonEnc(string idEnc)
        {
            var filter = Builders<Facture>.Filter.Eq("IdEnc", idEnc);
            var update = Builders<Facture>.Update
                .Set(x => x.MntRST, "0")
                .Set(x => x.Impayee, "0");

            _repository.factures.UpdateOne(filter, update);
            return true;
        }

        public void DeleteImpayeesByUser(string login)
        {
            _repository.factures.DeleteMany(h => h.Usr == login && h.Impayee == "1");
        }

        public List<Facture> ListByEncaissement(string idEnc)
        {
            var filter = Builders<Facture>.Filter.Eq("IdEnc", idEnc);
            return _repository.factures.Find(filter).ToList();
        }

        public void DeleteByContrat(string contrat)
        {
            _repository.factures.DeleteMany(h => h.Contrat == contrat);
        }

        public List<Facture> ListFactureByUser(string login)
        {
            throw new NotImplementedException();
        }

        public void DeleteByUserAndContrat(string login, string idContrat)
        {
            _repository.factures.DeleteMany(f => f.Usr == login && f.IdAbn == idContrat);

        }

         public void DeleteByUser(string login)
        {
            _repository.factures.DeleteMany(f => f.Usr == login);

        }

        public List<Facture> ListImpayeesByUserAndContrat(string login, string idContrat)
        {
            var filter = (Builders<Facture>.Filter.Eq("Usr", login) &
                Builders<Facture>.Filter.Eq("Impayee", "1") &
                Builders<Facture>.Filter.Eq("IdAbn", idContrat));
            return _repository.factures.Find(filter).SortBy(f => f.Annee).SortBy(f => f.Periode).ToList();

        }

        public List<Facture> ListByPdlAndUsr(string idPdl, string login)
        {
            var filter = (Builders<Facture>.Filter.Eq("IdPdl", idPdl) &
                Builders<Facture>.Filter.Eq("Usr", login));
            return _repository.factures.Find(filter).ToList();
        }

        public Facture GetByIdbaseAndUser(string idBase, string usr)
        {
            var filter = (Builders<Facture>.Filter.Eq("IdBase", idBase) &
                Builders<Facture>.Filter.Eq("Usr", usr));
            return _repository.factures.Find(filter).FirstOrDefault();
        }

        public Facture GetByIdFactBaseAndUser(string idFactBases, string usr)
        {
           var filter = (Builders<Facture>.Filter.Eq("IdFactBase", idFactBases) &
                Builders<Facture>.Filter.Eq("Usr", usr));
            return _repository.factures.Find(filter).FirstOrDefault();
        }
    }
}