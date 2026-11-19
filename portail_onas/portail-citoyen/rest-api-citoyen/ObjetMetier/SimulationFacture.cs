namespace ObjetMetier {
    public class SimulationFacture {
        public int SagId { get; set; }
        public int SptId { get; set; }
        public int EquId { get; set; }
        public int MrdPreviousId { get; set; }
        public int IndexPrecedent { get; set; }
        public int IndexCourant { get; set; }
        public int Consommation { get; set; }
        public double Montant { get; set; }
        public string Error { get; set; }

        public string RetourCompteur {
            get {
                if (IndexPrecedent > 0 && IndexCourant > 0) {
                    if (IndexCourant >= IndexPrecedent) {
                        return "0";
                    } else {
                        return "1";
                    }
                } else {
                    return "";
                }
            }
        }
    }
}