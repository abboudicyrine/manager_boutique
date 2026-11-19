using System.Collections.Generic;
using ObjetMetier;

namespace IGestionMetier {
    public interface IGestionReclamation {
        void Create (Reclamation reclamation);
        List<Reclamation> ListByUser (string user);

        int CountByUser (string user);

        List<Reclamation> ListByPdlAndUser (string idPdl, string user);

        void RecupLastMrdBySpt (SimulationFacture simulationFacture);
        
        void SimulationFacture (SimulationFacture simulationFacture);
        bool PrepareReclamation(Reclamation reclamation);
    }
}