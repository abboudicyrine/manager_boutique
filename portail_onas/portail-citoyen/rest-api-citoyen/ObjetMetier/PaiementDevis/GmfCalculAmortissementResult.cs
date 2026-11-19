using System;

namespace ObjetMetier.PaiementDevis
{
    /// <summary>
    /// Résultat retourné par la procédure Oracle PK_FACILITE_PAIEMENT.proc_calcul_amortissement.
    /// Toutes les valeurs financières proviennent exclusivement du SIC Oracle.
    /// </summary>
    public class GmfCalculAmortissementResult
    {
        public decimal MontantFacture { get; set; }
        public decimal MontantPremierVersement { get; set; }
        public int NombreAnnees { get; set; }
        public decimal MontantCredit { get; set; }
        public decimal MontantCapital { get; set; }
        public decimal MontantInteret { get; set; }
        public int NombreEcheances { get; set; }
    }
}
