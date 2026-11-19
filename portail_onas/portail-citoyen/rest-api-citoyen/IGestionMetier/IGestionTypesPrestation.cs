using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace IGestionMetier
{
    public interface IGestionTypesPrestation
    {
        List<TypesPrestation> ListAll();
        void DeleteAll();
        void CreateMany(List<TypesPrestation> ListTypesPrestation);

        TypesPrestation GetByIdBase(string idBase);
    }
}
