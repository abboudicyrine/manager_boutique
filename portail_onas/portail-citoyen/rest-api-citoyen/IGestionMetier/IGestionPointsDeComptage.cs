using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier {
    public interface IGestionPointsDeComptage {
        PointsDeComptage GetByIdBase (string idBase);
        PointsDeComptage GetByIdWithAllDetails (string idBase, string idClient);
        PointsDeComptage GetByIdWithAllDetails2 (string idContrat, string login);
        void DeleteAll ();
        void CreateMany (List<PointsDeComptage> ListPointsDeComptage);
        void DeleteByUser (string login);
        void DeleteByPdl (string refPdl);
        void DeleteByUserAndContrat (string login, string idContrat);
        PointsDeComptage GetByIdBaseAndUsr (string idBase, string usr);
    }
}