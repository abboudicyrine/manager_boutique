using IGestionMetier;
using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using System.Threading.Tasks;
using Microsoft.Extensions.Options;
using MongoDB.Driver;

namespace GestionMetier
{
    public class GestionTypesPrestation : IGestionTypesPrestation
    {
        private readonly MongoRepository _repository = null;
        public GestionTypesPrestation(MongoRepository repository)
        {
            _repository = repository;
        }

        public async Task<IEnumerable<TypesPrestation>> ListAll()
        {
            return await _repository.typesprestations.Find(_ => true).ToListAsync();
        }

        public void CreateMany(List<TypesPrestation> ListTypesPrestation)
        {
            if (ListTypesPrestation.Count > 0)
                _repository.typesprestations.InsertMany(ListTypesPrestation);
        }

        public void DeleteAll()
        {
            var filter = new FilterDefinitionBuilder<TypesPrestation>().Empty;
            _repository.typesprestations.DeleteMany(filter);
        }
    }
}
