using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;

namespace ObjetMetier.PaiementDevis
{
    [BsonIgnoreExtraElements]
    public class Devis : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != ObjectId.Empty ? Id.ToString() : null;

        // Oracle SIC Synchronized Fields
        public string SicDevisId { get; set; }           // ID_DEVIS from Oracle (normalized string, e.g. "543540")
        public string ReferenceDevis { get; set; }        // REF_DEVIS from Oracle (e.g. "DEV-2026-001")
        public string TypeDevis { get; set; }             // Normalized code: "FULL_WORKS" | "TECHNICAL_SUPPORT" | "UNKNOWN"
        public string LibelleDevisSic { get; set; }       // Raw LIB_DEVIS from Oracle ("DEVIS TRAVAUX", "DEVIS SURVEILLANCE")
        
        [BsonRepresentation(BsonType.Decimal128)]
        public decimal Montant { get; set; }              // MNT_DEVIS from Oracle (TTC amount)
        public string Devise { get; set; } = "TND";
        public DateTime DateDevis { get; set; }           // DTE_DEVIS from Oracle (exact date, no UTC conversion assumed)

        // Relation to Portail Branchement
        public string NumeroPrestationSic { get; set; }   // NUM_DOS from Oracle (matches Branchement.NumeroPrestationSic)
        public ObjectId? BranchementId { get; set; }      // Matching Branchement._id
        public string ReferenceDemande { get; set; }      // Matching Branchement.NumeroDemande (e.g. "BR-202608-0001")
        public string CitizenLogin { get; set; }          // USR from Oracle / Usr from Branchement

        // SIC Dossier Metadata
        public string NomDossier { get; set; }            // NOM_DOS from Oracle (e.g. dossier type)
        public string DroitFacilite { get; set; }         // DROIT_FACILITE from Oracle ("O", "N", "1", "0", etc.)

        // Document Metadata (NO CREDENTIALS STORED)
        public string NuxeoPath { get; set; }             // ALL_PATH from Oracle (e.g. "/onasdomaine/workspaces/Onas/.../Devis.pdf")

        // Passive Lifecycle Fields (for future phases; no business logic executes in Phase 1)
        public DateTime? DateExpiration { get; set; }     // DateDevis + 90 days
        public bool IsExpired { get; set; }               // Passive flag
        public bool ValidatedByOffice { get; set; }       // Passive flag (extension by subscriber office)
        public DateTime? DateValidationOffice { get; set; }
        public bool IsActive { get; set; } = true;        // Passive flag (superseded when new recalculation occurs)

        // Portal Payment Fields
        public bool IsPaid { get; set; } = false;
        public DateTime? PaidAtUtc { get; set; }
        public string PaymentTransactionId { get; set; }

        // Synchronization Metadata
        public DateTime SyncedAtUtc { get; set; }
        public DateTime? SicUpdatedAtUtc { get; set; }
    }
}
