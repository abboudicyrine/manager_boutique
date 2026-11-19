using ObjetMetier;
using System;

namespace ObjetMetier.Branchement
{
    public class ProprietaireSonedeInfo
    {
        public bool Success { get; set; }
        public string Message { get; set; }

        public string ReferenceSonede { get; set; }
        public string ContratSonede { get; set; }
        public string ReferencePrestation { get; set; }
        public string ReferencePartenaire { get; set; }

        public string NomProprietaire { get; set; }
        public string Proprietaire { get; set; }
        public string Nom { get; set; }
        public string Prenom { get; set; }

        public string TypePieceIdentite { get; set; }
        public string NumPieceIdentite { get; set; }

        public string Telephone { get; set; }
        public string Email { get; set; }

        public string Adresse { get; set; }
        public string CodePostal { get; set; }

        public string CodeArrondissement { get; set; }
        public string LibelleArrondissement { get; set; }

        public string CodeGouvernorat { get; set; }
        public string LibelleGouvernorat { get; set; }

        public string StatutContrat { get; set; }
        public string TypeClient { get; set; }

        public DateTime? DateDerniereMaj { get; set; }
    }
}
