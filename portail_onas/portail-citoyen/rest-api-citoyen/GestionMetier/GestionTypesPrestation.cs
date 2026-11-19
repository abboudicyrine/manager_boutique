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
        public GestionTypesPrestation(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }

        public List<TypesPrestation> ListAll()
        {
            return  _repository.typesprestations.Find(_ => true).ToList();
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

        public TypesPrestation GetByIdBase(string idBase)
        {
            var filter = Builders<TypesPrestation>.Filter.Eq ("IdBase", idBase);
            var list =  _repository.typesprestations.Find (filter).ToList ();
            if (list!= null && list.Count>0){
                return list[0];
            }else{
                return null;
            }
        }
    }
}
