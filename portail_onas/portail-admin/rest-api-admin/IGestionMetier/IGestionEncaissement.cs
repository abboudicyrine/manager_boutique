using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using ObjetMetier.PaiementDevis;

namespace IGestionMetier {
    public interface IGestionEncaissement {
        void CreateForListFacture (Encaissement enc);
        string GetMontantEncaissementByRefe (string reference);
        bool UpdateReponseSps (string reference, string reponseSps);
        bool UpdateEncaissement (string reference, string reponseSps, string autorisation);
        Encaissement GetWithListFacture (string id);
        bool IntegrerEncaissement (string encaissement);
        bool ValidateEncaissement (string idString, string approvalCode, ResponseOrderStatus orderStatus);
        bool RejectEncaissement (string idString, ResponseOrderStatus orderStatus);
        bool UpdateExternalOrderId (Encaissement encaissement);
        void UdpdateSynch (Encaissement enc);
        List<Encaissement> ListASynchroniser ();
        long GetCountEncPtt ();
        Encaissement GetByIdForPtt (string idForPtt);
        Encaissement ValidateEncaissementForPtt (string objectId, string idForPtt, string authId);
        bool UpdateErreurPttByIdPtt (string idForPtt, string htmlBodyError);
        bool UpdateResponsePttByIdPtt (string idForPtt, string htmlBodyResponse);
        List<Encaissement> GetEncaissementsBysearch (ChercherPaiement chercherPaiement);
        List<Encaissement> GetEncaissementsNotConfirm (ChercherPaiement chercherPaiement);
        Encaissement ConfirmerPaiement (InitPaiementTraced initPaiementTraced);
        Encaissement GetById (string id);
        List<Encaissement> ListByUserASynchroniser (string login);
    }
}