using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier {
    public class GestionReleve : IGestionReleve {
        private readonly MongoRepository _repository = null;
        public GestionReleve (MongoRepository repository) {
            _repository = repository;
        }
        public GestionReleve (IOptions<Settings> settings) {
            _repository = new MongoRepository (settings);
        }

        public List<Releve> ListByPdl (string idPdl) {
            var filter = Builders<Releve>.Filter.Eq ("IdPdl", idPdl);
            return _repository.releves.Find (filter).ToList ();
        }

        public void CreateMany (List<Releve> ListReleve) {
            if (ListReleve.Count > 0)
                _repository.releves.InsertMany (ListReleve);
        }

        public void DeleteAll () {
            var filter = new FilterDefinitionBuilder<Releve> ().Empty;
            _repository.releves.DeleteMany (filter);
        }

        public void DeleteByPdl (string idPdl) {
            _repository.releves.DeleteMany (h => h.IdPdl == idPdl);
        }

         public void DeleteByUser (string usr) {
            _repository.releves.DeleteMany (h => h.Usr == usr);
        }

        public void DeleteByUserAndContrat (string login, string idPdl) {
            _repository.releves.DeleteMany (f => f.Usr == login && f.IdPdl == idPdl);
        }

        public List<Releve> ListByPdlAndUsr (string idPdl, string login) {
            var filter = (Builders<Releve>.Filter.Eq ("IdPdl", idPdl) &
                Builders<Releve>.Filter.Eq ("Usr", login));
            return _repository.releves.Find (filter).ToList ();
        }
    }
}