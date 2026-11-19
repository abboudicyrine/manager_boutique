using ObjetMetier;
using ObjetMetier.Synchronisation;

namespace IGestionMetier {
    public interface IGestionHistoSynchronisation {
        HistoSynchronisation GetLastByNomObjet (string nomObjet);
        void Create (HistoSynchronisation histoSynchronisation);
        void UpdateDernierHistoSynch(HistoSynchronisation histoSynchronisation);
    }
}