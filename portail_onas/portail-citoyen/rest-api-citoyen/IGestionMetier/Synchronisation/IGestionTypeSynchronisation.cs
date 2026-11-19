using ObjetMetier.Synchronisation;
using System.Collections.Generic;
using ObjetMetier;

namespace IGestionMetier.Synchronisation
{
    public interface IGestionTypeSynchronisation
    {
         List<TypeSynchronisation> ListAll();

         List<TypeSynchronisation> ListAllActif();
         void UpdateForce (TypeSynchronisation typeSynchronisation);
         List<TypeSynchronisation> ListUtlActif ();
    }
}