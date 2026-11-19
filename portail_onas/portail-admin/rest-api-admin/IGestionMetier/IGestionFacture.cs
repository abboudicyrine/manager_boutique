using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier {
    public interface IGestionFacture {
        Task<Facture> GetByIdBase (string idBase);
        List<Facture> ListByPdl (string idPdl);
        Task<IEnumerable<Facture>> ListImpayeesByClient (string idClient);
        int NbreImpayeesByClient (string idClient);
        int NbreImpayeesByUtilisateur (string login);
        Task<IEnumerable<Facture>> ListImpayeesByUser (string login);
        Task<IEnumerable<Facture>> ListFactureByUser (string login);
        List<Facture> ListByAbn (string idAbn);
        void DeleteAllHisto ();
        void DeleteAllImpayees ();
        void CreateMany (List<Facture> ListFacture);
        bool UpdatePaiement (string idFact, string idEnc, string user);
        Task<bool> UpdateImpayees (string idFact);
        void DeleteImpayeesByUser (string login);
        void DeleteHistoByUser (string login);
        List<Facture> ListByEncaissement (string idEnc);
        void DeleteByContrat (string contrat);
        Task<bool> UpdateImpayeesSelonEnc (string idEnc);
        void DeleteByUserAndContrat (string login, string idContrat);
        List<Facture> ListImpayeesByUserAndContrat (string login, string idContrat);
        List<Facture> ListByPdlAndUsr (string idPdl, string login);
    }
}