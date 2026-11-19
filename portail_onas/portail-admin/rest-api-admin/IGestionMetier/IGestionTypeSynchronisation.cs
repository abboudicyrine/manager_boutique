using System.Collections.Generic;
using ObjetMetier;
using ObjetMetier.Synchronisation;

namespace IGestionMetier
{
    public interface IGestionTypeSynchronisation
    {
         List<TypeSynchronisation> ListAll();

         List<TypeSynchronisation> ListAllActif();
         void UpdateForce (TypeSynchronisation typeSynchronisation);
         List<TypeSynchronisation> ListUtlActif ();
        void UpdateForceTrace(SynchronisationObject synchronisationObject);
    }
}