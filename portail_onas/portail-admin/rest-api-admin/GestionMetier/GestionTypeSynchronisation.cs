using ObjetMetier.Synchronisation;
using System;
using System.Collections.Generic;
using IGestionMetier;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier {
    public class GestionTypeSynchronisation : IGestionTypeSynchronisation {
        private readonly MongoRepository _repository = null;

        public GestionTypeSynchronisation (MongoRepository repository) {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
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

        public void UpdateForceTrace(SynchronisationObject synchronisationObject)
        {
            try
            {
                var filter = Builders<TypeSynchronisation>.Filter.Eq("NomObjet", synchronisationObject.NomObjet);
                var update = Builders<TypeSynchronisation>.Update
                    .Set(x => x.Force, "1");
                _repository.typeSynchronisations.UpdateOne(filter, update);
            }
            catch(Exception ex)
            {
                throw ex;
            }
            
        }
    }
}