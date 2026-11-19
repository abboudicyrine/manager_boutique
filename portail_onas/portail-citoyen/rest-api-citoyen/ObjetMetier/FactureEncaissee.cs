using System.Globalization;
using MongoDB.Bson.Serialization.Attributes;

namespace ObjetMetier
{
    public class FactureEncaissee
    {
        public string idBase { get; set; }
        public string Mnt { get; set; }
        public string Reference { get; set; }
        public string Contrat { get; set; }
        [BsonIgnoreIfNull]
        public string Periode { get; set; }

        [BsonIgnore]
        public string MntFormatted
        {
            get
            {
                return double.Parse(Mnt, CultureInfo.GetCultureInfo("fr")).ToString("0.000", CultureInfo.GetCultureInfo("fr"));
            }
        }


    }
}