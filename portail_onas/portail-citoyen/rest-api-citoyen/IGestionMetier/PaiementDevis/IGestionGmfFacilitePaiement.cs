using ObjetMetier.PaiementDevis;
using System.Threading;
using System.Threading.Tasks;

namespace IGestionMetier.PaiementDevis
{
    /// <summary>
    /// Contrat d'appel du calcul de facilité de paiement via le SIC Oracle (PK_FACILITE_PAIEMENT).
    /// </summary>
    public interface IGestionGmfFacilitePaiement
    {
        Task<GmfCalculAmortissementResult> CalculerAmortissementAsync(
            decimal montantFacture,
            decimal montantPremierVersement,
            int nombreAnnees,
            CancellationToken cancellationToken = default);
    }
}
