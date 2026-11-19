using ObjetMetier.Synchronisation;
﻿using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;

namespace IGestionMetier.Synchronisation {
    public interface IGestionSynchronisation {
        void SynchroniserByUserAndContrat (Abonnement abn);
        void PremiereSynchronisationByUser(string usr);
    }
}