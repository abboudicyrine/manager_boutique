namespace ObjetMetier.PaiementDevis
{
    public class DevisSyncResult
    {
        public int OracleRowsRead { get; set; }
        public int QuotesInserted { get; set; }
        public int QuotesUpdated { get; set; }
        public int QuotesUnresolved { get; set; }
        public int QuotesAmbiguous { get; set; }
        public int QuotesRecalculatedDeactivated { get; set; }
        public int ProcessedCount => QuotesInserted + QuotesUpdated;
        public bool Success { get; set; } = true;
        public string ErrorMessage { get; set; }
    }
}
