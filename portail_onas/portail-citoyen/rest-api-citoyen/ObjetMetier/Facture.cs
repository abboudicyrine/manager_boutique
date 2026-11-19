using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text;
using System.Globalization;


namespace ObjetMetier
{
    public class Facture: ObjetPersistant
    {
        public string IdBase { get; set; }
        public string IdPayeur { get; set; }
        public string Usr { get; set; }
        public string IdAbn { get; set; }
        public string IdPdl { get; set; }
        public string Reference { get; set; }
        public string Contrat { get; set; }
        public string Train { get; set; }
        public string Annee { get; set; }
        public string Periode { get; set; }
        public string CodeType { get; set; }
        public string Type { get; set; }
        public string NamePayeur { get; set; }
        public string AdressPai { get; set; }
        public string DateCalc { get; set; }
        public string DateOff { get; set; }
        public string DateExig { get; set; }
        public string IdFactBase { get; set; }
        public string MntHT { get; set; }
        public string MntTVA { get; set; }
        public string MntTTC { get; set; }
        public string MntRST { get; set; }
        public string Lot { get; set; }
        public string Impayee { get; set; }
        public string IdEnc { get; set; }
        [BsonIgnoreIfNull]
        public string NameProp { get; set; }

        [BsonIgnore]
        public string IdFactAvoir { get; set; }


        [BsonIgnore]
        public DateTime DateOfficialisation {
            get {
                return Convert.ToDateTime (DateOff,CultureInfo.GetCultureInfo("fr"));
            }

            set {; }
        }

        [BsonIgnore]
        public double NetAPayer {
            get {
                return double.Parse (MntRST);
            }
        }

        [BsonIgnore]
        public string MntHTFormated {
            get {
                return double.Parse (MntHT,CultureInfo.GetCultureInfo("fr")).ToString ("0.000",CultureInfo.GetCultureInfo("fr"));
            }
        }

        [BsonIgnore]
        public string MntTVAFormated {
            get {
                return double.Parse (MntTVA,CultureInfo.GetCultureInfo("fr")).ToString ("0.000",CultureInfo.GetCultureInfo("fr"));
            }
        }

        [BsonIgnore]
        public string MntTTCFormated {
            get {
                return double.Parse (MntTTC,CultureInfo.GetCultureInfo("fr")).ToString ("0.000",CultureInfo.GetCultureInfo("fr"));
            }
        }

        [BsonIgnore]
        public string MntRSTFormated {
            get {
                return double.Parse (MntRST,CultureInfo.GetCultureInfo("fr")).ToString ("0.000",CultureInfo.GetCultureInfo("fr"));
            }
        }

        [BsonIgnore]
        public int AnneePeriodeForSort {
            get {
                return Convert.ToInt32 (Annee + Periode);
            }
        }
    }
}