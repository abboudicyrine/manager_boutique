using System.Collections.Generic;
using GestionMetierGmf;
using IGestionMetier;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionLigneFacture : IGestionLigneFacture
    {
        GestionGmfLigneFacture _gestionGmfLigneFacture;
        public List<LigneFacture> ListByIdFacture(int idFacture)
        {
            _gestionGmfLigneFacture = new GestionGmfLigneFacture();
            return _gestionGmfLigneFacture.ListByFacture(idFacture);
        }
    }
}