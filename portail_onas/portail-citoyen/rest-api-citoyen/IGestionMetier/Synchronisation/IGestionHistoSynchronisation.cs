using ObjetMetier.Synchronisation;
using ObjetMetier;

namespace IGestionMetier.Synchronisation {
    public interface IGestionHistoSynchronisation {
        HistoSynchronisation GetLastByNomObjet (string nomObjet);
        void Create (HistoSynchronisation histoSynchronisation);
        void UpdateDernierHistoSynch(HistoSynchronisation histoSynchronisation);
    }
}