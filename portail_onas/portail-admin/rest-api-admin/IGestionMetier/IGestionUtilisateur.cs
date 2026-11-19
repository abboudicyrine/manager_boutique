using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier
{
    public interface IGestionUtilisateur
    {
        Utilisateur Authentification(string login, string mdp);
        void DeleteAll();
        void DeleteByUser(string login);
        void CreateMany(List<Utilisateur> ListUtilisateur);
        void Create(Utilisateur utilisateur);
        Task<Utilisateur> GetByLogin(Utilisateur utilisateur);
        Task<Utilisateur> GetById(string id);
        Task<bool> Validate(string id);
        Utilisateur AddContrat(string login, string contrat);
        Utilisateur EnleverBranchement(HistoRoleClient histoRoleClient);
        bool MotPasseOubliee(Utilisateur utilisateur);
        bool ChangeMdp(Utilisateur utilisateur);
        bool SendMailContact(Message message);
        Task<Utilisateur> GetByLoginFromLocalDb(Utilisateur utilisateur);
        List<Utilisateur> GetAllUtilisateurs(ChercherUtilisateur chercherUsers);
        List<Utilisateur> ListWithoutDtCreate();
        Task<Utilisateur> GetByLogin(string login);
        Utilisateur InitialisePassword(InitTraced initTraced, string mdpNotHash, string mdp);
        Task<Utilisateur> ActivateUser(InitTraced initTraced);

    }
}