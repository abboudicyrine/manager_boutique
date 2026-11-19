using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using GMF.GestionMetierGmf;

namespace GestionMetier
{
    public class GestionHistoRoleClient : IGestionHistoRoleClient
    {
        private IGestionFacture _gestionFacture;
        IGestionHistoReclamation _gestionHistoReclamation;
        private readonly MongoRepository _repository = null;
        public GestionHistoRoleClient(MongoRepository repository)
        {
            _repository = repository;
        }
        public GestionHistoRoleClient(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }

        public bool ExistByClientAndPdl(string idClient, string idPdl)
        {
            var filter = (Builders<HistoRoleClient>.Filter.Eq("IdClient", idClient) & Builders<HistoRoleClient>.Filter.Eq("IdPdl", idPdl));
            List<HistoRoleClient> list = _repository.historoleclients.Find(filter).ToList();
            if (list.Count > 0)
                return true;
            else
                return false;
        }

        public HistoRoleClient GetByUserAndContrat(string login, string idContrat)
        {
            var filter = (Builders<HistoRoleClient>.Filter.Eq("Usr", login) & Builders<HistoRoleClient>.Filter.Eq("IdContrat", idContrat));
            List<HistoRoleClient> list = _repository.historoleclients.Find(filter).ToList();
            if (list.Count > 0)
                return list[0];
            else
                return null; ;
        }

        public List<HistoRoleClient> ListByClient(string idClient)
        {
            return _repository.historoleclients.Find(new BsonDocument { { "IdClient", idClient.ToString() } }).ToList();
        }

        public List<HistoRoleClient> ListByUser(string login)
        {
            var filter = Builders<HistoRoleClient>.Filter.Eq("Usr", login);
            return _repository.historoleclients.Find(filter).ToList();
        }

        public void CreateMany(List<HistoRoleClient> ListHistoRoleClient)
        {
            if (ListHistoRoleClient.Count > 0)
                _repository.historoleclients.InsertMany(ListHistoRoleClient);
        }

        public void DeleteAll()
        {
            var filter = new FilterDefinitionBuilder<HistoRoleClient>().Empty;
            _repository.historoleclients.DeleteMany(filter);
        }

        public void DeleteByUser(string login)
        {
            _repository.historoleclients.DeleteMany(h => h.Usr == login);
        }

        public void DeleteByContrat(string contrat)
        {
            _repository.historoleclients.DeleteMany(h => h.Contrat == contrat);
        }

        public void DeleteByUserAndContrat(string login, string idContrat)
        {
            _repository.historoleclients.DeleteMany(f => f.Usr == login && f.IdContrat == idContrat);
        }

        public void SynchroniserNameProp()
        {
            GestionGmfHistoRoleClient gestionGmfHistoRoleClient = new GestionGmfHistoRoleClient();
            List<HistoRoleClient> list = _repository.historoleclients.Find(_ => true).ToList();
            foreach (HistoRoleClient histoRoleClient in list)
            {
                if (String.IsNullOrEmpty(histoRoleClient.NameProp))
                {
                    long idContrat = long.Parse(histoRoleClient.IdContrat);
                    String nameProp = gestionGmfHistoRoleClient.GetNameProp(histoRoleClient.Usr, idContrat);
                    var filter = Builders<HistoRoleClient>.Filter.Eq("_id", histoRoleClient.Id);
                    var update = Builders<HistoRoleClient>.Update
                        .Set(x => x.NameProp, nameProp);
                    _repository.historoleclients.UpdateOne(filter, update);
                }

            }
        }
    }
}