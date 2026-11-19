using ObjetMetier.Synchronisation;
using System;
using IGestionMetier;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier {
    public class GestionHistoSynchronisation : IGestionHistoSynchronisation {
        private readonly MongoRepository _repository = null;

        public GestionHistoSynchronisation (MongoRepository repository) {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
        }

        public HistoSynchronisation GetLastByNomObjet (string nomObjet){
            var filter = (Builders<HistoSynchronisation>.Filter.Eq ("NomObjet", nomObjet) &
                Builders<HistoSynchronisation>.Filter.Eq ("EstDernier", "1") &
                Builders<HistoSynchronisation>.Filter.Eq ("Etat", "1"));
            return _repository.histoSynchronisations.Find (filter).FirstOrDefault ();
        }

        public void Create (HistoSynchronisation histoSynchronisation){
            _repository.histoSynchronisations.InsertOne(histoSynchronisation);
        }

        public void UpdateDernierHistoSynch(HistoSynchronisation histoSynchronisation){
            var filter0 = Builders<HistoSynchronisation>.Filter.Eq ("NomObjet", histoSynchronisation.NomObjet)
            & Builders<HistoSynchronisation>.Filter.Eq ("EstDernier", "1");
            var update0 = Builders<HistoSynchronisation>.Update
                .Set (x => x.EstDernier,  "0");

            _repository.histoSynchronisations.UpdateOne (filter0, update0);
            
            var filter = Builders<HistoSynchronisation>.Filter.Eq ("_id", histoSynchronisation.Id);
            var update = Builders<HistoSynchronisation>.Update
                .Set (x => x.DateFin,  DateTime.Now.ToUniversalTime())
                .Set (x => x.EstDernier,  "1")
                .Set (x => x.Etat,  string.IsNullOrEmpty(histoSynchronisation.Etat) ? "1" : histoSynchronisation.Etat)
                .Set (x => x.NombreElements, histoSynchronisation.NombreElements)
                .Set (x => x.Message, histoSynchronisation.Message)
                .Set (x => x.Erreur, histoSynchronisation.Erreur)
                .Set (x => x.Administrateur, histoSynchronisation.Administrateur);
            _repository.histoSynchronisations.UpdateOne (filter, update);
        }
    }
}