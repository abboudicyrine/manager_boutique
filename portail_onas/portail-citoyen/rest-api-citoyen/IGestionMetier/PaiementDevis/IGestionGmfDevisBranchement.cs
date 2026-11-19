using ObjetMetier.PaiementDevis;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace IGestionMetier.PaiementDevis
{
    public interface IGestionGmfDevisBranchement
    {
        Task<List<SicDevisBranchementRow>> ListAllDevisDepuisGmfAsync(CancellationToken cancellationToken = default);
        Task<List<SicDevisBranchementRow>> ListDevisByNumDosDepuisGmfAsync(string numDos, CancellationToken cancellationToken = default);
        Task<List<SicDevisBranchementRow>> ListDevisByUserDepuisGmfAsync(string usr, CancellationToken cancellationToken = default);
        List<SicDevisBranchementRow> ListAllDevisDepuisGmf();
        List<SicDevisBranchementRow> ListDevisByNumDosDepuisGmf(string numDos);
        List<SicDevisBranchementRow> ListDevisByUserDepuisGmf(string usr);
    }
}
