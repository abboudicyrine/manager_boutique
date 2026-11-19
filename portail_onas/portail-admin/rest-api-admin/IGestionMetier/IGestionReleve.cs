using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace IGestionMetier
{
    public interface IGestionReleve
    {
       List<Releve> ListByPdl(string idPdl);
        void DeleteAll();
        void CreateMany(List<Releve> ListReleve);
        void DeleteByPdl(string idPdl);
        void DeleteByUserAndContrat(string login, string idContrat);
        List<Releve> ListByPdlAndUsr(string idPdl, string login);
        void DeleteByUser (string usr);
    }
}
