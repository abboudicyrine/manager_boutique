using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace IGestionMetier
{
    public interface IGestionHistoRoleClient
    {
        List<HistoRoleClient> ListByClient(string idClient);
        List<HistoRoleClient> ListByUser(string login);
        bool ExistByClientAndPdl(string idClient, string idPdl);
        HistoRoleClient GetByUserAndContrat(string login, string idContrat);
        void DeleteAll();
        void CreateMany(List<HistoRoleClient> ListHistoRoleClient);
        void DeleteByUser(string login);
        void DeleteByContrat(string contrat);
        void DeleteByUserAndContrat(string login, string idContrat);
        void SynchroniserNameProp();
    }
}
