namespace ObjetMetier.Document
{
    public enum DocumentStatus
    {
        ACTIVE,
        ARCHIVED,
        SOFT_DELETED,
        FILE_MISSING
    }

    public enum DocumentValidationStatus
    {
        PENDING,
        ACCEPTED,
        REJECTED
    }

    public enum DocumentModule
    {
        BRANCHEMENT,
        COMMUNICATION,
        PAIEMENT,
        OTHER
    }
}
