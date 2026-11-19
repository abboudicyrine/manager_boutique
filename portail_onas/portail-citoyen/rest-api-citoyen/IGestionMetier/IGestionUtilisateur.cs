using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier {
    public interface IGestionUtilisateur {
        Utilisateur Authentification (string login, string mdp);
        void DeleteAll ();
        void CreateMany (List<Utilisateur> ListUtilisateur);
        void Create (Utilisateur utilisateur);
        Utilisateur GetByLogin (Utilisateur utilisateur);
        Utilisateur GetById (string id);
        bool Validate (string id);
        Utilisateur AddContrat (HistoRoleClient histoRoleClient);
        Utilisateur EnleverBranchement (HistoRoleClient histoRoleClient);
        bool MotPasseOubliee (Utilisateur utilisateur);
        bool ChangeMdp (Utilisateur utilisateur);
        bool SendMailContact (Message message);
        Utilisateur GetByLoginFromLocalDb (Utilisateur utilisateur);
        void ReenvoiMailValidation(Utilisateur utilisateur);
        Utilisateur ModifierUser(Utilisateur utilisateur);
        void CorrigerIdBase();
        void ChargerInformationsAccueil(Utilisateur utilisateur);
        Utilisateur GetByCodeOnas(Utilisateur utilisateur);
        bool VerifieCodeOnas(Utilisateur utilisateur);
    }
}