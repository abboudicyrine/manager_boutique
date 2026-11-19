using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier
{
    public interface IGestionFacture
    {
        Facture GetByIdBase(string idBase);
        List<Facture> ListByPdl(string idPdl);
        List<Facture> ListImpayeesByClient(string idClient);
        int NbreImpayeesByClient(string idClient);
        int NbreImpayeesByUtilisateur(string login);
        List<Facture> ListImpayeesByUser(string login);
        List<Facture> ListFactureByUser(string login);
        List<Facture> ListByAbn(string idAbn);
        void DeleteAllHisto();
        void DeleteAllImpayees();
        void CreateMany(List<Facture> ListFacture);
        bool UpdatePaiement(string idFact, string idEnc, string user);
        bool UpdateImpayees(string idFact);
        void DeleteImpayeesByUser(string login);
        List<Facture> ListByEncaissement(string idEnc);
        void DeleteByContrat(string contrat);
        bool UpdateImpayeesSelonEnc(string idEnc);
        void DeleteByUserAndContrat(string login, string idContrat);
        List<Facture> ListImpayeesByUserAndContrat(string login, string idContrat);
        List<Facture> ListByPdlAndUsr(string idPdl, string login);

        Facture GetByIdbaseAndUser(string idBase, string usr);

        Facture GetByIdFactBaseAndUser(string idFactBases, string usr);
        void DeleteByUser(string login);

    }
}