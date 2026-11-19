using System.Collections.Generic;
using ObjetMetier;

namespace IGestionMetier {
    public interface IGestionLigneFacture {
        List<LigneFacture> ListByIdFacture (int idFacture);
    }
}