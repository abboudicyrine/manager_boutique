using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier {
    public class GestionAbonnement : IGestionAbonnement {
        private readonly MongoRepository _repository = null;

        public GestionAbonnement (MongoRepository repository) {
            _repository = repository;
        }

        public GestionAbonnement (IOptions<Settings> settings) {
            _repository = new MongoRepository (settings);
        }

        public Abonnement GetByPdl (string idPdl) {
            var filter = Builders<Abonnement>.Filter.Eq ("IdPdl", idPdl);
            return _repository.abonnements.Find (filter).FirstOrDefault ();
        }

        public void CreateMany (List<Abonnement> ListAbonnement) {
            if (ListAbonnement.Count > 0)
                _repository.abonnements.InsertMany (ListAbonnement);
        }

        public void DeleteAll () {
            var filter = new FilterDefinitionBuilder<Abonnement> ().Empty;
            _repository.abonnements.DeleteMany (filter);
        }

        public void DeleteByUser (string login) {
            _repository.abonnements.DeleteMany (h => h.Usr == login);
        }

        public void DeleteByContrat (string contrat) {
            _repository.abonnements.DeleteMany (h => h.Reference == contrat);
        }

        public void DeleteByUserAndContrat (string login, string idContrat) {
            _repository.abonnements.DeleteMany (h => h.Usr == login && h.IdBase == idContrat);

        }

        public bool ExistByReferenceAndUser (string reference, string user) {
            var filter = (Builders<Abonnement>.Filter.Eq ("Reference", reference) &
                Builders<Abonnement>.Filter.Eq ("Usr", user.ToLower ())
            );
            long nbre = _repository.abonnements.Find (filter).Count();
            if (nbre > 0)
                return true;
            return false;
        }

        public Abonnement GetByPdlAndUsr(string idPdl, string login)
        {
            var filter = (Builders<Abonnement>.Filter.Eq ("IdPdl", idPdl) &
            Builders<Abonnement>.Filter.Eq ("Usr", login));
            return _repository.abonnements.Find (filter).FirstOrDefault ();
        }
    }
}