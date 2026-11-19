using ObjetMetier;
using ObjetMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace IGestionMetier.PaiementDevis
{
    public interface ISicQuoteProvider
    {
        Task<List<SicQuoteContextResult>> GetQuotesAsync(
            string prestationNumber,
            CancellationToken cancellationToken = default);

        Task<List<SicQuoteContextResult>> GetQuotesByBranchementAsync(
            MongoDB.Bson.ObjectId branchementId,
            CancellationToken cancellationToken = default);
    }

    public class SicQuoteContextResult
    {
        // TODO SIC VIEW CONTRACT - à finaliser après livraison de la vue par Hassen.
        public string NumeroPrestation { get; set; }
        public string NumeroDemande { get; set; }
        public string IdDevis { get; set; }
        public string ReferenceDevis { get; set; }
        public string TypeDevis { get; set; } // FULL_WORKS or TECHNICAL_SUPPORT
        public decimal MontantTtc { get; set; }
        public string Devise { get; set; } = "TND";
        public DateTime? DateGeneration { get; set; }
        public DateTime? DateExpiration { get; set; }
        public string StatutDevis { get; set; }
        public string PdfReference { get; set; } // Identifiant documentaire sécurisé
        public string CategorieClient { get; set; }
        public bool ClientSonede { get; set; }
        public bool EligibleFacilite { get; set; }
        public decimal MontantMinimumPremierVersement { get; set; }
        public decimal TauxInteret { get; set; }
        public bool ValidatedByOffice { get; set; }
        public DateTime? DateValidationOffice { get; set; }
    }
}
