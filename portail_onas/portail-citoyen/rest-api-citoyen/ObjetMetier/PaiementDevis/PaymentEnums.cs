using ObjetMetier;
using System;

namespace ObjetMetier.PaiementDevis
{
    public enum QuoteType
    {
        FullWorks,
        TechnicalSupport
    }

    public enum PaymentMethod
    {
        WebClickToPay,
        BankTransfer,
        CcpTransfer,
        Facility
    }

    public enum PaymentStatus
    {
        Draft,
        Pending,
        Redirected,
        AwaitingProofValidation,
        AwaitingCommitment,
        AwaitingFirstInstallment,
        Succeeded,
        Failed,
        Rejected,
        Cancelled,
        Expired
    }
}
