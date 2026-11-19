using IGestionMetier;
using Microsoft.Extensions.Options;
using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestionMetier
{
    public class GestionCompte: IGestionCompte
    {
        private readonly MongoRepository _repository = null;
        public GestionCompte(MongoRepository repository)
        {
            _repository = repository;
        }
    }
}
