using IGestionMetier;
using Microsoft.Extensions.Options;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionCompte: IGestionCompte
    {
        private readonly MongoRepository _repository = null;
        public GestionCompte(MongoRepository repository)
        {
            _repository = repository;
        }

        public GestionCompte(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }
    }
}
