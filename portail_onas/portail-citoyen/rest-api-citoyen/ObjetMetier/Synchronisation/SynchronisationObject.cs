using ObjetMetier;
﻿using System;
using System.Collections.Generic;
using System.Text;

namespace ObjetMetier.Synchronisation {
    public class SynchronisationObject {
        public int Id { get; set; }
        public string ViewValue { get; set; }
        public string NomObjet {
            get {
                switch (this.Id) {

                    case 3:
                        return "ABN";
                    case 4:
                        return "IMPY";
                    case 5:
                        return "HFACT";
                    case 6:
                        return "HREL";
                    case 7:
                        return "HRECLAM";
                    case 8:
                        return "UTL";
                    default:
                        return "";
                }
            }
        }
    }
}