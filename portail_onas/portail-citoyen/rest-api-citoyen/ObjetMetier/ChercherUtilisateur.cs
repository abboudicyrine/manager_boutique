using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace ObjetMetier {
    public class ChercherUtilisateur {
        public string Login { get; set; }
        public DateTime? DateMinCreation { get; set; }
        public DateTime? DateMaxCreation { get; set; }
        public DateTime? DateMinValidation { get; set; }
        public DateTime? DateMaxValidation { get; set; }
        public string Statut { get; set; }

        // Extended properties for admin search and pagination
        public string Name { get; set; }
        public string TelPro { get; set; }
        public string Reference { get; set; }
        public int? Page { get; set; }
        public int? PageSize { get; set; }
        public int? Skip { get; set; }
        public int? Limit { get; set; }

        public DateTime? DateCreationMinForFilter {
            get {
                if (DateMinCreation != null) {
                    return DateTime.Parse (DateMinCreation.Value.ToString ("dd/MM/yyyy" + " 00:00"),CultureInfo.GetCultureInfo("fr")).AddHours (1);
                }
                return null;
            }
        }

        public DateTime? DateCreationMaxForFilter {
            get {
                if (DateMaxCreation != null) {
                    return DateTime.Parse (DateMaxCreation.Value.ToString ("dd/MM/yyyy" + " 23:59"),CultureInfo.GetCultureInfo("fr")).AddHours (1);
                }
                return null;
            }
        }

        public DateTime? DateValidationMinForFilter {
            get {
                if (DateMinValidation != null) {
                    return DateTime.Parse (DateMinValidation.Value.ToString ("dd/MM/yyyy" + " 00:00"),CultureInfo.GetCultureInfo("fr")).AddHours (1);
                }
                return null;
            }
        }

        public DateTime? DateValidationMaxForFilter {
            get {
                if (DateMaxValidation != null) {
                    return DateTime.Parse (DateMaxValidation.Value.ToString ("dd/MM/yyyy" + " 23:59"),CultureInfo.GetCultureInfo("fr")).AddHours (1);
                }
                return null;
            }
        }

        public string LoginForFilter {
            get {
                if (!string.IsNullOrEmpty(Login)) {
                    return Login.Trim().ToLower();
                }
                return null;
            }
        }
    }
}