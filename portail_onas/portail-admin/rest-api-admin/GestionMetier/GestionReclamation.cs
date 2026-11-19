using ObjetMetier.Synchronisation;
using System;
using System.Collections.Generic;
using GestionMetierGmf;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionReclamation : IGestionReclamation
    {
        private readonly MongoRepository _repository = null;

        public GestionReclamation(MongoRepository repository)
        {
            _repository = repository;

        }
        public void Create(Reclamation reclamation)
        {
            _repository.reclamations.InsertOne(reclamation);
        }

        public List<Reclamation> ListByUser(string user)
        {
            var filter = Builders<Reclamation>.Filter.Eq("Usr", user) &
                Builders<Reclamation>.Filter.Eq("Etat", "0");
            return _repository.reclamations.Find(filter).ToList();
        }

        public int CountByUser(string user)
        {
            var filter = Builders<Reclamation>.Filter.Eq("Usr", user) &
                Builders<Reclamation>.Filter.Eq("Etat", "0");
            return _repository.reclamations.Find(filter).ToList().Count;
        }

        public List<Reclamation> ListByPdlAndUser(string idPdl, string user)
        {
            var filter = Builders<Reclamation>.Filter.Eq("Usr", user) &
                Builders<Reclamation>.Filter.Eq("IdPdl", idPdl) &
                Builders<Reclamation>.Filter.Eq("Etat", "0");
            return _repository.reclamations.Find(filter).ToList();
        }

        public void TestSynchroniseReclamation(Reclamation reclamation)
        {
            GestionGmfReclamation gestionGmfReclamation = new GestionGmfReclamation();
            List<Reclamation> listReclam = new List<Reclamation> { reclamation };
            gestionGmfReclamation.SynchroniserReclamation(reclamation.Id.ToString(), listReclam);
            FilterDefinition<Reclamation> filter = null;
            UpdateDefinition<Reclamation> update = null;
            listReclam.ForEach(reclamation =>
            {
                filter = Builders<Reclamation>.Filter.Eq("Id", reclamation.Id);
                update = Builders<Reclamation>.Update
                    .Set(x => x.IdBase, reclamation.IdBase);
                _repository.reclamations.UpdateOne(filter, update);
            });
        }

        public int SynchroniserReclamationsApprouvees(string numLot)
        {
            int nbreReclamSynchro = 0;
            var filter = Builders<Reclamation>.Filter.Eq("Etat", ((int)EtatReclamationEnum.ASynchroniser).ToString());
            List<Reclamation> listReclamASynchro = _repository.reclamations.Find(filter).ToList();
            GestionGmfReclamation gestionGmfReclamation = new GestionGmfReclamation();
            if (listReclamASynchro.Count > 0)
            {
                gestionGmfReclamation.SynchroniserReclamation(numLot, listReclamASynchro);
                List<Reclamation> listReclamSynchro = gestionGmfReclamation.ListReclamationSynchroniser(numLot);
                nbreReclamSynchro = listReclamSynchro.Count;
                FilterDefinition<Reclamation> filterUpdate = null;
                UpdateDefinition<Reclamation> update = null;
                listReclamSynchro.ForEach(r =>
                {
                    filterUpdate = Builders<Reclamation>.Filter.Eq("Id", r.Id);
                    update = Builders<Reclamation>.Update
                        .Set(x => x.IdBase, r.IdBase)
                        .Set(x => x.MessageSynchro, r.MessageSynchro)
                        .Set(x => x.IdHistoSynchro, numLot)
                        .Set(x => x.Etat, !String.IsNullOrEmpty(r.IdBase) ?
                            ((int)EtatReclamationEnum.Synchronisee).ToString() :
                            ((int)EtatReclamationEnum.ProblemeSynchro).ToString());
                    _repository.reclamations.UpdateOne(filterUpdate, update);
                });
                gestionGmfReclamation.DeleteReclamationFromTmpByLot(numLot);
            }
            return nbreReclamSynchro;
        }

        public List<Reclamation> ListActivePourSynchro()
        {
            var filter = Builders<Reclamation>.Filter.Eq("Etat", ((int)EtatReclamationEnum.Creer).ToString()) |
                Builders<Reclamation>.Filter.Eq("Etat", ((int)EtatReclamationEnum.ProblemeSynchro).ToString());
            List<Reclamation> listReclam = _repository.reclamations.Find(filter).ToList();
            listReclam.ForEach(r => r.IdString = r.Id.ToString());
            return listReclam;
        }

        public void ChangeEtatSynchronisation(SynchroReclamation synchroReclamation)
        {
            FilterDefinition<Reclamation> filterUpdate = null;
            UpdateDefinition<Reclamation> update = null;
            synchroReclamation.ListReclamation.ForEach(r =>
            {
                filterUpdate = Builders<Reclamation>.Filter.Eq("Id", new ObjectId(r.IdString));
                update = Builders<Reclamation>.Update
                    .Set(x => x.Etat, synchroReclamation.Etat);
                _repository.reclamations.UpdateOne(filterUpdate, update);
            });
        }

        public void RecupererRefAbn()
        {
            var filter = Builders<Reclamation>.Filter.Exists("RefAbn", false);
            List<Reclamation> listReclam = _repository.reclamations.Find(filter).ToList();
            GestionGmfReclamation gestionGmfReclamation = new GestionGmfReclamation();
            foreach (var reclam in listReclam)
            {
                string refAbn = gestionGmfReclamation.GetRefAbn(Convert.ToInt32(reclam.IdAbn));
                FilterDefinition<Reclamation> filterUpdate = Builders<Reclamation>.Filter.Eq("Id", reclam.Id);
                UpdateDefinition<Reclamation> update = Builders<Reclamation>.Update
                    .Set(x => x.RefAbn, refAbn);
                _repository.reclamations.UpdateOne(filterUpdate, update);
            }
        }
    }
}