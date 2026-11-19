using IGestionMetier;
using Microsoft.Extensions.Options;
using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using System.Threading.Tasks;
using MongoDB.Driver;
using MongoDB.Bson;
using System.Linq;


namespace GestionMetier
{
    public class GestionHistoRoleClient : IGestionHistoRoleClient
    {
        private readonly MongoRepository _repository = null;
        public GestionHistoRoleClient(MongoRepository repository)
        {
            _repository = repository;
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
                return null;;
        }

        public async Task<IEnumerable<HistoRoleClient>> ListByClient(string idClient)
        {
            return await _repository.historoleclients.Find(new BsonDocument { { "IdClient", idClient.ToString() } }).ToListAsync();
        }

        public IEnumerable<HistoRoleClient> ListByUser(string login)
        {
            var query = from historoleclient in _repository.historoleclients.AsQueryable()
                        join pointsdecomptage in _repository.pointsdecomptages.AsQueryable()
                        on historoleclient.IdPdl equals pointsdecomptage.IdBase
                        into listHistRolePdl
                        where (historoleclient.Usr == login)
                        select new HistoRoleClient{
                            IdPdl = historoleclient.IdPdl,
                            IdContrat = historoleclient.IdContrat,
                            Contrat = historoleclient.Contrat,
                            AdressPdl = historoleclient.AdressPdl,
                            NameProp = listHistRolePdl.First().NameProp,
                            Usr = historoleclient.Usr
                        };
            return query.ToList();
            //return await _repository.historoleclients.Find(new BsonDocument { { "Usr", login } }).ToListAsync();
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

        public void DeleteByUserAndContrat (string login, string idContrat) {
            _repository.historoleclients.DeleteMany (f => f.Usr == login && f.IdContrat == idContrat);
        }
    }
}
