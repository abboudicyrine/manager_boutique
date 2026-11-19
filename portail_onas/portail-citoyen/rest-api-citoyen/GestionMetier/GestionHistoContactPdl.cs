using IGestionMetier;
using Microsoft.Extensions.Options;
using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestionMetier
{
    public class GestionHistoContactPdl: IGestionHistoContactPdl
    {
        private readonly MongoRepository _repository = null;
        public GestionHistoContactPdl(MongoRepository repository)
        {
            _repository = repository;
        }
        public GestionHistoContactPdl(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }
    }
}
