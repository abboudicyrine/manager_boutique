using ObjetMetier.Synchronisation;
using IGestionMetier.Synchronisation;
using GMF.GestionMetierGmf.Synchronisation;
using GMF.GestionMetierGmf;
using System.Collections.Generic;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier.Synchronisation {
    public class GestionTypeSynchronisation : IGestionTypeSynchronisation {
        private readonly MongoRepository _repository = null;

        public GestionTypeSynchronisation (MongoRepository repository) {
            _repository = repository;
        }
        

        public List<TypeSynchronisation> ListAll () {
            return _repository.typeSynchronisations.Find (_ => true).ToList ();
        }

        public List<TypeSynchronisation> ListAllActif () {
            var filter = Builders<TypeSynchronisation>.Filter.Ne ("Force", "-1");
            return _repository.typeSynchronisations.Find (filter).ToList ();

        }

        public List<TypeSynchronisation> ListUtlActif () {
            var filter = (Builders<TypeSynchronisation>.Filter.Ne ("Force", "-1") &
                Builders<TypeSynchronisation>.Filter.Eq ("NomObjet", "UTL"));
            return _repository.typeSynchronisations.Find (filter).ToList ();

        }

        public void UpdateForce (TypeSynchronisation typeSynchronisation) {
            var filter = Builders<TypeSynchronisation>.Filter.Eq ("_id", typeSynchronisation.Id);
            var update = Builders<TypeSynchronisation>.Update
                .Set (x => x.Force, "0");
            _repository.typeSynchronisations.UpdateOne (filter, update);
        }
    }
}