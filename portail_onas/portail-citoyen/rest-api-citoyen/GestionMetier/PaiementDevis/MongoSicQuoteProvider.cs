using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.PaiementDevis;
using Microsoft.Extensions.Logging;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.PaiementDevis;

namespace GestionMetier.PaiementDevis
{
    public class MongoSicQuoteProvider : ISicQuoteProvider
    {
        private readonly MongoRepository _repository;
        private readonly ILogger<MongoSicQuoteProvider> _logger;

        public MongoSicQuoteProvider(
            MongoRepository repository,
            ILogger<MongoSicQuoteProvider> logger = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _logger = logger;
        }

        public async Task<List<SicQuoteContextResult>> GetQuotesAsync(
            string prestationNumber,
            CancellationToken cancellationToken = default)
        {
            if (string.IsNullOrWhiteSpace(prestationNumber))
            {
                return new List<SicQuoteContextResult>();
            }

            var trimmedPrestation = prestationNumber.Trim();
            var filter = Builders<Devis>.Filter.And(
                Builders<Devis>.Filter.Eq(d => d.NumeroPrestationSic, trimmedPrestation),
                Builders<Devis>.Filter.Eq(d => d.IsActive, true)
            );

            var devisList = await _repository.devis.Find(filter).ToListAsync(cancellationToken);
            return MapToResults(devisList);
        }

        public async Task<List<SicQuoteContextResult>> GetQuotesByBranchementAsync(
            ObjectId branchementId,
            CancellationToken cancellationToken = default)
        {
            if (branchementId == ObjectId.Empty)
            {
                return new List<SicQuoteContextResult>();
            }

            var filter = Builders<Devis>.Filter.And(
                Builders<Devis>.Filter.Eq(d => d.BranchementId, branchementId),
                Builders<Devis>.Filter.Eq(d => d.IsActive, true)
            );

            var devisList = await _repository.devis.Find(filter).ToListAsync(cancellationToken);
            return MapToResults(devisList);
        }

        private List<SicQuoteContextResult> MapToResults(List<Devis> devisList)
        {
            var results = new List<SicQuoteContextResult>();
            if (devisList == null || devisList.Count == 0) return results;

            // Group by TypeDevis to detect multiple active same-type anomalies (Section 18)
            var groups = devisList.GroupBy(d => d.TypeDevis ?? "UNKNOWN");

            foreach (var group in groups)
            {
                bool hasAmbiguity = group.Count() > 1;
                if (hasAmbiguity)
                {
                    _logger?.LogWarning("Multiple active quotes ({Count}) detected for TypeDevis {TypeDevis}. Anomaly flagged to prevent arbitrary payment.", group.Count(), group.Key);
                }

                // Deterministically take the latest by DateDevis, then by SyncedAtUtc
                var d = group.OrderByDescending(x => x.DateDevis).ThenByDescending(x => x.SyncedAtUtc).First();

                // Facility eligibility: evaluate DROIT_FACILITE from Oracle V_PORT_DEVIS_BRANCHEMENT with fallback to NomDossier
                bool isSonedeIndividual = !string.IsNullOrWhiteSpace(d.NomDossier) &&
                    d.NomDossier.IndexOf("BRANCHEMENT INDIVIDUEL CLIENT SONEDE", StringComparison.OrdinalIgnoreCase) >= 0;

                bool eligibleFacilite;
                if (!string.IsNullOrWhiteSpace(d.DroitFacilite))
                {
                    var df = d.DroitFacilite.Trim().ToUpperInvariant();
                    eligibleFacilite = df == "O" || df == "1" || df == "OUI" || df == "TRUE" || df == "Y" || df == "YES";
                }
                else
                {
                    eligibleFacilite = isSonedeIndividual;
                }

                // Centralized expiration date calculation
                DateTime effectiveExpiration = DevisExpirationHelper.GetEffectiveExpirationDate(d.DateExpiration, d.DateDevis);

                results.Add(new SicQuoteContextResult
                {
                    NumeroPrestation = d.NumeroPrestationSic,
                    NumeroDemande = d.ReferenceDemande,
                    IdDevis = d.SicDevisId ?? d.IdString,
                    ReferenceDevis = d.ReferenceDevis,
                    TypeDevis = d.TypeDevis, // "FULL_WORKS" or "TECHNICAL_SUPPORT"
                    MontantTtc = d.Montant,
                    Devise = d.Devise ?? "TND",
                    DateGeneration = d.DateDevis,
                    DateExpiration = effectiveExpiration,
                    StatutDevis = hasAmbiguity ? "AMBIGUOUS" : (d.IsActive ? "VALIDE" : "INACTIF"),
                    PdfReference = !string.IsNullOrWhiteSpace(d.NuxeoPath) ? (d.SicDevisId ?? d.IdString) : null,
                    CategorieClient = (isSonedeIndividual || eligibleFacilite) ? "PARTICULIER" : "AUTRE",
                    ClientSonede = isSonedeIndividual || eligibleFacilite,
                    EligibleFacilite = eligibleFacilite,
                    ValidatedByOffice = d.ValidatedByOffice,
                    DateValidationOffice = d.DateValidationOffice
                });
            }

            return results;
        }
    }
}
