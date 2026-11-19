using ObjetMetier;
using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;

namespace IGestionMetier
{
    public interface IGestionHistoReclamation
    {
        List<HistoReclamation> ListByPdl(string idPdl, string login);
        Task<IEnumerable<HistoReclamation>> ListAnnuleesByClient(string idClient);
        Task<IEnumerable<HistoReclamation>> ListEnCoursByClient(string idClient);
        Task<IEnumerable<HistoReclamation>> ListAnnuleesByUser(string login);
        Task<IEnumerable<HistoReclamation>> ListEnCoursByUser(string login);
        int NbreAnnulByClient(string idClient);
        int NbreEnCoursByClient(string idClient);
        int NbreAnnulByUtilisateur(string login);
        int NbreEnCoursByUtilisateur(string login);
        void DeleteAll();
        void CreateMany(List<HistoReclamation> ListHistoReclamation);
        void DeleteByUser(string login);
        void DeleteByContrat(string contrat);
        void DeleteByUserAndContrat(string login, string idContrat);
        List<HistoReclamation> ListByPdlAndUsr(string idPdl, string login);
    }
}
