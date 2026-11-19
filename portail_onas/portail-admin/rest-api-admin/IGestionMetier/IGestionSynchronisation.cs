using System;
using System.Collections.Generic;
using System.Text;
using System.Threading.Tasks;
using ObjetMetier;

namespace IGestionMetier {
    public interface IGestionSynchronisation {
        void SynchroniserByUserAndContrat (Abonnement abn);
    }
}