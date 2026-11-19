using ObjetMetier;
using System;

namespace ObjetMetier.Synchronisation
{
    public class SynchronisationRunResult
    {
        public string NomObjet { get; set; }
        public string Libelle { get; set; }
        public bool Success { get; set; }
        public string Status { get; set; }
        public int? ProcessedCount { get; set; }
        public DateTime StartedAt { get; set; }
        public DateTime FinishedAt { get; set; }
        public long DurationMs { get; set; }
        public string Message { get; set; }
        public object Details { get; set; }
    }
}
