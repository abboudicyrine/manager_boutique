using ObjetMetier;
using ObjetMetier.Branchement;
using BranchementEntity = ObjetMetier.Branchement.Branchement;

namespace IGestionMetier
{
    public interface IGestionBranchementNotification
    {
        bool SendStatusNotification(BranchementEntity branchement, string targetEtat, string lang = "fr");
        bool SendVoirieNotification(BranchementEntity branchement, string eventType, string motif = null, string lang = "fr");
    }
}
