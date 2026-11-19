using ObjetMetier;
using ObjetMetier.Synchronisation;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace IGestionMetier
{
    public interface IGestionSynchronisationObject
    {
         List<SynchronisationObject> ListByRange(int deb, int fin);
         bool SynchronisationByAdmin(InitSynchro initSynchro);
    }
}
