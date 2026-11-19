using IGestionMetier;
using Microsoft.Extensions.Options;
using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;

namespace GestionMetier
{
    public class GestionPaiement : IGestionPaiement
    {
        private readonly MongoRepository _repository = null;
        private IGestionEncaissement _gestionEncaissment;
        private IGestionFacture _gestionFacture;
        public GestionPaiement(MongoRepository repository)
        {
            _repository = repository;
        }
        public GestionPaiement(IOptions<Settings> settings)
        {
            _repository = new MongoRepository(settings);
        }

        public string GetMontantEncaissementByRefe(string reference)
        {
            _gestionEncaissment = new GestionEncaissement(_repository);
            return _gestionEncaissment.GetMontantEncaissementByRefe(reference);

        }

        public bool UpdateEncaissement(string reference, string reponseSps, string autorisation)
        {
            _gestionEncaissment = new GestionEncaissement(_repository);
            return _gestionEncaissment.UpdateEncaissement(reference, reponseSps, autorisation);
        }

        public bool UpdateReponseSps(string reference, string reponseSps)
        {
            _gestionEncaissment = new GestionEncaissement(_repository);
            return _gestionEncaissment.UpdateReponseSps(reference, reponseSps);
        }

        public bool UpdateFactureEncaissees(string reference)
        {
            _gestionFacture = new GestionFacture(_repository);
            List<Facture> listFact = _gestionFacture.ListByEncaissement(reference);

            foreach(Facture fact in listFact)
            {
                _gestionFacture.UpdateImpayees(fact.IdBase);
            }
            return true;
        }
    }
}
