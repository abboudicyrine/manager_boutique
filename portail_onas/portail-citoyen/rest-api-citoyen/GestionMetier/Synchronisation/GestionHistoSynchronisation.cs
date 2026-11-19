using ObjetMetier.Synchronisation;
using IGestionMetier.Synchronisation;
using GMF.GestionMetierGmf.Synchronisation;
using GMF.GestionMetierGmf;
using System;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier.Synchronisation {
    public class GestionHistoSynchronisation : IGestionHistoSynchronisation {
        private readonly MongoRepository _repository = null;

        public GestionHistoSynchronisation (MongoRepository repository) {
            _repository = repository;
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
            var filter = Builders<HistoSynchronisation>.Filter.Eq ("_id", histoSynchronisation.Id);
            var update = Builders<HistoSynchronisation>.Update
                .Set (x => x.DateFin,  DateTime.Now)
                .Set (x => x.EstDernier,  "1")
                .Set (x => x.Etat,  "1");
            _repository.histoSynchronisations.UpdateOne (filter, update);
        }
    }
}