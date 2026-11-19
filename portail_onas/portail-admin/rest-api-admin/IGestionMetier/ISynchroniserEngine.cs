using ObjetMetier;
using ObjetMetier.Synchronisation;

namespace IGestionMetier
{
    public interface ISynchroniserEngine
    {
        SynchronisationTotalResult SynchronisationTotal(string nomObjet, InitSynchro initSynchro, string numLot);
    }
}
