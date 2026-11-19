using MongoDB.Bson;
using System;

namespace ObjetMetier.PaiementDevis
{
    /// <summary>
    /// Represents a raw row read from Oracle view GMF_CRM.V_PORT_DEVIS_BRANCHEMENT.
    /// Note: Technical credentials (Username, Password, Url) are read for view deserialization only;
    /// they MUST NEVER be persisted to MongoDB or returned in client API DTOs.
    /// </summary>
    public class SicDevisBranchementRow
    {
        public string IdDevis { get; set; }
        public string RefDevis { get; set; }
        public string LibDevis { get; set; }
        public decimal MntDevis { get; set; }
        public string NumDos { get; set; }
        public DateTime DteDevis { get; set; }
        public string NomDos { get; set; }
        public string Usr { get; set; }
        public string Username { get; set; }
        public string Password { get; set; }
        public string Url { get; set; }
        public string AllPath { get; set; }
        public string DroitFacilite { get; set; }

        /// <summary>
        /// Converts this raw Oracle row into a MongoDB Devis entity.
        /// Strictly omits technical credentials (Username, Password, Url).
        /// </summary>
        public Devis ToDevisEntity(ObjectId? branchementId = null, string referenceDemande = null)
        {
            var now = DateTime.UtcNow;
            return new Devis
            {
                SicDevisId = this.IdDevis?.Trim(),
                ReferenceDevis = this.RefDevis?.Trim(),
                LibelleDevisSic = this.LibDevis?.Trim(),
                TypeDevis = DevisTypeMapping.MapOracleLibToTypeDevis(this.LibDevis),
                Montant = this.MntDevis,
                Devise = "TND",
                DateDevis = this.DteDevis,
                NumeroPrestationSic = this.NumDos?.Trim(),
                BranchementId = branchementId,
                ReferenceDemande = referenceDemande?.Trim(),
                CitizenLogin = this.Usr?.Trim(),
                NomDossier = this.NomDos?.Trim(),
                NuxeoPath = this.AllPath?.Trim(),
                DroitFacilite = this.DroitFacilite?.Trim(),
                DateExpiration = this.DteDevis != DateTime.MinValue ? this.DteDevis.AddDays(90) : (DateTime?)null,
                IsExpired = false,
                ValidatedByOffice = false,
                DateValidationOffice = null,
                IsActive = true,
                SyncedAtUtc = now,
                SicUpdatedAtUtc = this.DteDevis != DateTime.MinValue ? this.DteDevis : (DateTime?)null
            };
        }
    }
}
