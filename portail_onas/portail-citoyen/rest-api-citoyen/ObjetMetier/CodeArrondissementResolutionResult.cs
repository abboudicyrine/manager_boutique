namespace ObjetMetier
{
    public class CodeArrondissementResolutionResult
    {
        public bool Success { get; set; }
        public string CodePostal { get; set; }
        public string CodeArrondissement { get; set; }
        public string LibelleArrondissementFr { get; set; }
        public string LibelleArrondissementAr { get; set; }
        public bool UsedDefault { get; set; }
        public string Source { get; set; }
        public string Message { get; set; }
    }
}
