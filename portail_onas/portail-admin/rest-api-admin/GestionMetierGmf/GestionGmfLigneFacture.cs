using System.Collections.Generic;
using System.Text;
using GMF.GestionMetierGmf;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GestionMetierGmf {
    public class GestionGmfLigneFacture {
        public List<LigneFacture> ListByFacture (int idFacture) {
            List<LigneFacture> listLignFact = new List<LigneFacture> ();
            LigneFacture lignFact = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();

                    sb.Append (" SELECT bil_id,codeligne,mht,mttc,mtva,nomligne,nomligne_a,numero,puht,qte ");
                    sb.Append (" FROM   V_PORT_LIGNEFACTURE ");
                    sb.Append (" WHERE  bil_id =  :bliID");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("bliID", idFacture);
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            lignFact = new LigneFacture {
                                IdFacture = OutilData.GetIntFromReader (reader, "bil_id").ToString (),
                                CodeArticle = OutilData.GetStringFromReader (reader, "codeligne"),
                                MntHT = OutilData.GetDoubleFromReader (reader, "mht").ToString (),
                                MntTTC = OutilData.GetDoubleFromReader (reader, "mttc").ToString (),
                                MntTVA = OutilData.GetDoubleFromReader (reader, "mtva").ToString (),
                                LibelleArticle = OutilData.GetStringFromReader (reader, "nomligne"),
                                LibelleArticleA = OutilData.GetStringFromReader (reader, "nomligne_a"),
                                Numero = OutilData.GetIntFromReader (reader, "numero").ToString (),
                                PrixUnt = OutilData.GetDoubleFromReader (reader, "puht").ToString (),
                                QteFact = OutilData.GetDoubleFromReader (reader, "qte").ToString ()
                            };
                            listLignFact.Add (lignFact);
                        }
                    }
                }
            }
            return listLignFact;
        }
    }
}