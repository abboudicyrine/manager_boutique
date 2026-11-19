using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier {
    public enum ActionEnum {
        StatUtilisateur = 1,
        StatPaiment = 2,
        InitMdp = 3,
        ActivationUser = 4,
        ForcerSynchro = 5,
        ConfirmerPaiement = 6,
        ForcerSynchroByUser = 7
    }
}