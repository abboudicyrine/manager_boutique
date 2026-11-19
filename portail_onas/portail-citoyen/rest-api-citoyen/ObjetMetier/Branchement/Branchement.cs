using ObjetMetier;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System.Collections.Generic;
using System;

namespace ObjetMetier.Branchement
{
    public class Branchement : ObjetPersistant
    {
        [BsonIgnore]
        public string IdString => Id != null ? Id.ToString() : null;

        public string IdBase { get; set; }
        public string NumeroDemande { get; set; } // e.g. "BR-YYYYMM-XXXXX"
        public string Etat { get; set; } // "0" = Brouillon, "1" = En attente de pièces jointes, "2" = En cours de traitement, "3" = Validée, "4" = Rejetée, "5" = Complément demandé, "10" = Paiement confirmé / dossier prêt
        public string StatutPaiement { get; set; }
        public string StatutDocuments { get; set; }
        public string Usr { get; set; }
        public string DateCreation { get; set; }
        public string DateValidation { get; set; }
        
        // Input Fields (Informations)
        public string Nature { get; set; } // "SIMPLE_BRANCHEMENT" or "LOTISSEMENT"
        public string OptionSonede { get; set; } // "EXISTANT" or "PAS_DE_BRANCHEMENT"
        public string Contrat { get; set; } // Reference SONEDE
        public string NumeroLotissement { get; set; } // Reference Lotissement
        public int? NombreLots { get; set; }
        public string FName { get; set; } // First name
        public string LName { get; set; } // Last name
        public string Name { get; set; } // Full name (FName + LName)
        public string TypePieceIdentite { get; set; } // e.g. "CIN", "PASSEPORT"
        public string NumPieceIdentite { get; set; } // CIN number
        public string TelMob { get; set; }
        public string Mail { get; set; }
        public string Adress { get; set; }
        public string CodePostal { get; set; }
        public string Categorie { get; set; }
        public string Execution { get; set; }
        
        // SONEDE Integration fields
        public string ReferenceSonede { get; set; }
        public string CodeArrondissement { get; set; }
        public string Proprietaire { get; set; }
        public string CodeArrondissementResolutionSource { get; set; }
        public bool? CodeArrondissementUsedDefault { get; set; }
        
        // Dynamic mapping properties
        public string CodeType { get; set; } // Maps to TypeBranchement
        public List<BranchementDocument> ListDocument { get; set; }
        public bool EstCertifie { get; set; }

        // Voirie workflow properties
        public string StatutVoirie { get; set; } // "NON_REQUISE", "REQUISE", "SOUMISE", "VALIDEE", "REFUSEE"
        public string MotifRejetVoirie { get; set; }
        public string DateDemandeVoirie { get; set; }
        public string DateValidationVoirie { get; set; }

        // Administrative treatment properties
        public string NumeroPrestationSic { get; set; }
        public string MotifRejet { get; set; }
        public string CommentaireRejet { get; set; }
        public string CommentaireComplement { get; set; }
        public string MotifTransfert { get; set; }
        public List<BranchementHistoryEntry> Historique { get; set; }
    }

    public class BranchementDocument
    {
        public string Code { get; set; }
        public string Libelle { get; set; }
        public string LibelleAr { get; set; }
        public string FileName { get; set; }
        public string FilePath { get; set; }
        public string MimeType { get; set; }
        public long? Size { get; set; }
        public string DateCreation { get; set; }
        public bool IsRequired { get; set; }
        public bool IsUploaded { get; set; }
        public string Stage { get; set; }
    }

    public enum BranchementWorkflowAction
    {
        Creation = 0,
        Validation = 1,
        Complement = 2,
        Rejet = 3,
        Transfert = 4,
        ComplementSubmitted = 5,
        PaymentInitiated = 6,
        PaymentProofUploaded = 7,
        PaymentFacilityValidated = 8,
        PaymentCompleted = 9,
        QuoteRefreshRequested = 10,
        CorrectionPrestationSic = 11,
        DevisValidatedByOffice = 12,
        VoirieRequested = 13,
        VoirieUploaded = 14,
        VoirieValidated = 15,
        VoirieRejected = 16
    }

    public class BranchementHistoryEntry
    {
        public DateTime DateAction { get; set; }
        public string StatutPrecedent { get; set; }
        public string StatutNouveau { get; set; }
        public string OperatorId { get; set; }
        public string OperatorLogin { get; set; }
        public string OperatorDisplayName { get; set; }
        public BranchementWorkflowAction Action { get; set; }
        public string Commentaire { get; set; }
        public string CommentaireInterne { get; set; }
    }
}
