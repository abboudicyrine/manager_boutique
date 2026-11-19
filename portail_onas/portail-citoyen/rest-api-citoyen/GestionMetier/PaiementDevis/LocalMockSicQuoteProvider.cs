using ObjetMetier;
using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;

namespace GestionMetier.PaiementDevis
{
    public class LocalMockSicQuoteProvider : ISicQuoteProvider
    {
        public Task<List<SicQuoteContextResult>> GetQuotesAsync(
            string prestationNumber,
            CancellationToken cancellationToken = default)
        {
            var results = new List<SicQuoteContextResult>();
            var normalizedPrestation = prestationNumber?.Trim().ToUpperInvariant();

            if (string.IsNullOrEmpty(normalizedPrestation) || normalizedPrestation == "PAY-NOTFOUND-001")
            {
                return Task.FromResult(results);
            }

            switch (normalizedPrestation)
            {
                case "PAY-FULL-001":
                    results.Add(new SicQuoteContextResult
                    {
                        NumeroPrestation = prestationNumber,
                        NumeroDemande = "BR-202607-00001",
                        IdDevis = "Q-FULL-001",
                        TypeDevis = "FULL_WORKS",
                        MontantTtc = 1250.000m,
                        Devise = "TND",
                        DateGeneration = DateTime.UtcNow.AddDays(-10),
                        DateExpiration = DateTime.UtcNow.AddDays(80),
                        StatutDevis = "VALIDE",
                        PdfReference = "pdf-full-001",
                        CategorieClient = "PARTICULIER",
                        ClientSonede = false,
                        EligibleFacilite = false,
                        ValidatedByOffice = false
                    });
                    break;

                case "PAY-BOTH-001":
                    results.Add(new SicQuoteContextResult
                    {
                        NumeroPrestation = prestationNumber,
                        NumeroDemande = "BR-202607-00002",
                        IdDevis = "Q-FULL-002",
                        TypeDevis = "FULL_WORKS",
                        MontantTtc = 1800.000m,
                        Devise = "TND",
                        DateGeneration = DateTime.UtcNow.AddDays(-5),
                        DateExpiration = DateTime.UtcNow.AddDays(85),
                        StatutDevis = "VALIDE",
                        PdfReference = "pdf-full-002",
                        CategorieClient = "PARTICULIER",
                        ClientSonede = false,
                        EligibleFacilite = false,
                        ValidatedByOffice = false
                    });

                    results.Add(new SicQuoteContextResult
                    {
                        NumeroPrestation = prestationNumber,
                        NumeroDemande = "BR-202607-00002",
                        IdDevis = "Q-TECH-002",
                        TypeDevis = "TECHNICAL_SUPPORT",
                        MontantTtc = 450.000m,
                        Devise = "TND",
                        DateGeneration = DateTime.UtcNow.AddDays(-5),
                        DateExpiration = DateTime.UtcNow.AddDays(85),
                        StatutDevis = "VALIDE",
                        PdfReference = "pdf-tech-002",
                        CategorieClient = "PARTICULIER",
                        ClientSonede = false,
                        EligibleFacilite = false,
                        ValidatedByOffice = false
                    });
                    break;

                case "PAY-FACILITY-001":
                    results.Add(new SicQuoteContextResult
                    {
                        NumeroPrestation = prestationNumber,
                        NumeroDemande = "BR-202607-00003",
                        IdDevis = "Q-FULL-003",
                        TypeDevis = "FULL_WORKS",
                        MontantTtc = 2000.000m,
                        Devise = "TND",
                        DateGeneration = DateTime.UtcNow.AddDays(-1),
                        DateExpiration = DateTime.UtcNow.AddDays(89),
                        StatutDevis = "VALIDE",
                        PdfReference = "pdf-full-003",
                        CategorieClient = "PARTICULIER",
                        ClientSonede = true,
                        EligibleFacilite = true,
                        MontantMinimumPremierVersement = 400.000m,
                        TauxInteret = 0.05m, // 5%
                        ValidatedByOffice = false
                    });
                    break;

                case "PAY-EXPIRED-001":
                    results.Add(new SicQuoteContextResult
                    {
                        NumeroPrestation = prestationNumber,
                        NumeroDemande = "BR-202607-00004",
                        IdDevis = "Q-FULL-004",
                        TypeDevis = "FULL_WORKS",
                        MontantTtc = 1500.000m,
                        Devise = "TND",
                        DateGeneration = DateTime.UtcNow.AddDays(-95),
                        DateExpiration = DateTime.UtcNow.AddDays(-5),
                        StatutDevis = "VALIDE",
                        PdfReference = "pdf-expired-004",
                        CategorieClient = "PARTICULIER",
                        ClientSonede = false,
                        EligibleFacilite = false,
                        ValidatedByOffice = false
                    });
                    break;

                default:
                    // Treat any unknown number starting with PAY as a standard mock full works devis
                    results.Add(new SicQuoteContextResult
                    {
                        NumeroPrestation = prestationNumber,
                        NumeroDemande = "BR-MOCK-" + normalizedPrestation,
                        IdDevis = "Q-MOCK-" + normalizedPrestation,
                        TypeDevis = "FULL_WORKS",
                        MontantTtc = 1000.000m,
                        Devise = "TND",
                        DateGeneration = DateTime.UtcNow.AddDays(-2),
                        DateExpiration = DateTime.UtcNow.AddDays(88),
                        StatutDevis = "VALIDE",
                        PdfReference = "pdf-mock",
                        CategorieClient = "PARTICULIER",
                        ClientSonede = false,
                        EligibleFacilite = false,
                        ValidatedByOffice = false
                    });
                    break;
            }

            return Task.FromResult(results);
        }

        public Task<List<SicQuoteContextResult>> GetQuotesByBranchementAsync(
            MongoDB.Bson.ObjectId branchementId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<SicQuoteContextResult>());
        }
    }
}
