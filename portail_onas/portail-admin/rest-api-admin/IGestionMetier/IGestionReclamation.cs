using System.Collections.Generic;
using ObjetMetier;
using ObjetMetier.Synchronisation;

namespace IGestionMetier {
    public interface IGestionReclamation {
        void Create (Reclamation reclamation);
        List<Reclamation> ListByUser (string user);
        int CountByUser (string user);
        List<Reclamation> ListByPdlAndUser (string idPdl, string user);
        void TestSynchroniseReclamation (Reclamation reclamation);
        int SynchroniserReclamationsApprouvees (string numLot);
        List<Reclamation> ListActivePourSynchro();
        void ChangeEtatSynchronisation(SynchroReclamation synchroReclamation);
        void RecupererRefAbn();
    }
}