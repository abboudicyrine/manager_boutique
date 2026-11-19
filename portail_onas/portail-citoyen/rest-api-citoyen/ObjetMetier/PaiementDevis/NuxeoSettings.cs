namespace ObjetMetier.PaiementDevis
{
    public class NuxeoSettings
    {
        public string BaseUrl { get; set; } = "http://172.16.50.15:8082/nuxeo/webservices/nuxeoremoting/getDocumentBlobsPath";
        public string Username { get; set; } = "ONASUSER";
        public string Password { get; set; } = "ONASUSER";
        public int TimeoutSeconds { get; set; } = 60;
        public int MaxDocumentSizeMb { get; set; } = 20;
    }
}
