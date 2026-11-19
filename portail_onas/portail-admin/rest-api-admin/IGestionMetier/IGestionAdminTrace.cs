using System.Collections.Generic;
using ObjetMetier;

namespace IGestionMetier
{
    public interface IGestionAdminTrace<T> where T:ObjetPersistant
    {
         AdminTrace Insert(AdminTrace adminTrace, T tObjectBefore, T tObjetAfter);

         List<AdminTrace> ListSelonRecherche(RechercheTrace rechercheTrace);
    }
}