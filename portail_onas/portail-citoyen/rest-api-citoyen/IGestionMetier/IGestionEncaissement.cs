using ObjetMetier.PaiementDevis;
﻿using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;

namespace IGestionMetier {
    public interface IGestionEncaissement {
        void CreateForListFacture (Encaissement enc);
        string GetMontantEncaissementByRefe (string reference);
        bool UpdateReponseSps (string reference, string reponseSps);
        bool UpdateEncaissement (string reference, string reponseSps, string autorisation);
        Encaissement GetWithListFacture (string id, string user);
        bool IntegrerEncaissement (string encaissement);
        bool ValidateEncaissement (string idString, ResponseOrderStatus orderStatus);
        bool RejectEncaissement (string idString, ResponseOrderStatus orderStatus);
        bool UpdateExternalOrderId (Encaissement encaissement);
        void UdpdateSynch (Encaissement enc);
        List<Encaissement> ListASynchroniser ();
        long GetCountEncPtt ();
        long GetCountEncPttByUsr (string usr);
        Encaissement GetByIdForPtt (string idForPtt);
        Encaissement ValidateEncaissementForPtt (string idForPtt, string authId);
        bool UpdateErreurPttByIdPtt (string idForPtt, string htmlBodyError);
        bool UpdateResponsePttByIdPtt (string idForPtt, string htmlBodyResponse);
        bool PrepareEncaissement(Encaissement encaissement);
        void TmpIntegrerForPTT();
    }
}