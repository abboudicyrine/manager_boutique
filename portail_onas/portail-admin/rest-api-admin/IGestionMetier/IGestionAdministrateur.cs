using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;

namespace IGestionMetier
{
    public interface IGestionAdministrateur
    {
        Administrateur Authentification(Administrateur administrateur);
        List<Administrateur> ListAll();
        void ChangeMdp(Administrateur administrateur);
        Administrateur InitialisePassword(InitTraced initTraced, string mdpNotHash, string mdp);
        bool ChangerStatut(Administrateur administrateur);
        bool Update(Administrateur administrateur);
        bool Delete(string id);
    }
}
