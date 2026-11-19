namespace ObjetMetier.Communication
{
    public enum CommunicationType
    {
        TEXT,
        ATTACHMENT,
        PAYMENT
    }

    public enum CommunicationStatus
    {
        DRAFT,
        SENT,
        READ,
        RESPONDED,
        CLOSED
    }
}
