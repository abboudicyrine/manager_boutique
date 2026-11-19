using ObjetMetier.PaiementDevis;
using System.Threading;
using System.Threading.Tasks;

namespace IGestionMetier.PaiementDevis
{
    public interface IGestionDevisSynchronisation
    {
        DevisSyncResult SynchroniserDevis(string targetLogin = null, CancellationToken cancellationToken = default);
        Task<DevisSyncResult> SynchroniserDevisAsync(string targetLogin = null, CancellationToken cancellationToken = default);
    }
}
