using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace IGestionMetier
{
    public interface IGestionAbonnement
    {
        Abonnement GetByPdl(string idPdl);
        void DeleteAll();
        void CreateMany(List<Abonnement> ListAbonnement);
        void DeleteByUser(string login);
        void DeleteByContrat(string contrat);
        void DeleteByUserAndContrat(string login, string idContrat);
        bool ExistByReferenceAndUser(string reference, string user);
        Abonnement GetByPdlAndUsr(string idPdl, string login);
    }
}
