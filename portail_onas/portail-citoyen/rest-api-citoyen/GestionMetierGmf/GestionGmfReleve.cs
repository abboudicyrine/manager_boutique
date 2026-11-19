using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf {
    public class GestionGmfReleve {
        public List<Releve> ListReleveDepuisGmf () {
            List<Releve> listRel = new List<Releve> ();
            Releve releve = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT id, idPdl, annee, periode, jdate, ancienIdx, nvlIdx, conso, correction, usr ");
                    sb.Append (" FROM   V_PORT_RELEVES ");
                    cmd.CommandText = sb.ToString ();
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            releve = CreateFromReader (reader);
                            listRel.Add (releve);
                        }
                    }
                }
            }
            return listRel;
        }

        public List<Releve> ListReleveByUserDepuisGmf (string login, long idPdl) {
            List<Releve> listRel = new List<Releve> ();
            Releve releve = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT id, idPdl, annee, periode, jdate, ancienIdx, nvlIdx, conso, correction, usr ");
                    sb.Append (" FROM   V_PORT_RELEVES ");
                    sb.Append (" WHERE  idPdl = :idPdl ");
                    sb.Append (" AND    usr = :login ");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("idPdl", idPdl);
                    cmd.Parameters.Add ("login", login);

                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            releve = CreateFromReader (reader);
                            listRel.Add (releve);
                        }
                    }
                }
            }
            return listRel;
        }

        private Releve CreateFromReader (OracleDataReader reader) {
            return new Releve {
                IdBase = OutilData.GetIntFromReader (reader, "id").ToString (),
                    IdPdl = OutilData.GetIntFromReader (reader, "idPdl").ToString (),
                    Annee = OutilData.GetIntFromReader (reader, "annee").ToString (),
                    Periode = OutilData.GetIntFromReader (reader, "periode").ToString (),
                    Date = OutilData.GetDateTimeFromReader (reader, "jdate").ToLongDateString (),
                    AncienIdx = OutilData.GetIntFromReader (reader, "ancienIdx").ToString (),
                    NvlIdx = OutilData.GetIntFromReader (reader, "nvlIdx").ToString (),
                    Conso = OutilData.GetIntFromReader (reader, "conso").ToString (),
                    Correction = OutilData.GetIntFromReader (reader, "correction").ToString (),
                    Usr = OutilData.GetStringFromReader (reader, "usr")
            };
        }
    }
}