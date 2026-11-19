using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ObjetMetier {
    public class ChercherPaiement {
        public string Usr { get; set; }
        public string type { get; set; }
        public string Etat { get; set; }
        public string EtatSync { get; set; }
        public DateTime? DateMinEnc { get; set; }
        public DateTime? DateMaxEnc { get; set; }
        public string Contrat { get; set; }
        public string NumAuth { get; set; }
        public float? Montant { get; set; }
        public string IdPaiement { get; set; }
        
        
        public DateTime? DateMinEncForFiltre {
            get {
                if (DateMinEnc != null) {
                    return DateTime.Parse (DateMinEnc.Value.ToString("dd/MM/yyyy" + " 00:00"),CultureInfo.GetCultureInfo("fr")).AddHours (1);
                }
                return null;
            }
        }
        public DateTime? DateMaxEncForFiltre {
            get {
                if (DateMaxEnc != null) {
                    return DateTime.Parse (DateMaxEnc.Value.ToString ("dd/MM/yyyy" + " 23:59"),CultureInfo.GetCultureInfo("fr")).AddHours (1);
                }
                return null;
            }
        }
        public string UsrForFilter {
            get {
                if (!string.IsNullOrEmpty (Usr)) {
                    return Usr.Trim ().ToLower ();
                }
                return null;
            }
        }

        public string MontantForFilter {
            get {
                if (Montant!=null) {
                    return Montant.Value.ToString("F3");
                }
                return null;
            }
        }
    }
}