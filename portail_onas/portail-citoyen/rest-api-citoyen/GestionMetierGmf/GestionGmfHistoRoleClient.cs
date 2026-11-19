using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf {
    public class GestionGmfHistoRoleClient {
        public List<HistoRoleClient> ListHistoRoleClientDepuisGmf () {
            List<HistoRoleClient> listHistoRoleClient = new List<HistoRoleClient> ();
            HistoRoleClient histoRoleClient = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT hrc.id, hrc.idclient, hrc.usr, hrc.idpdl, hrc.refpdl, hrc.idContrat, hrc.contrat, ");
                    sb.Append ("        hrc.adresspdl, hrc.prop, hrc.abonne, hrc.payeur, hrc.autres, hrc.nameProp, hrc.estPurementOnas ");
                    sb.Append (" FROM   v_port_historoleclients hrc ");
                    cmd.CommandText = sb.ToString ();
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            histoRoleClient = CreateFromReader (reader);
                            listHistoRoleClient.Add (histoRoleClient);
                        }
                    }
                }
            }
            return listHistoRoleClient;
        }

        public List<HistoRoleClient> ListHistoRoleClientByUserDepuisGmf (string login, string idContrat) {
            List<HistoRoleClient> listHistoRoleClient = new List<HistoRoleClient> ();
            HistoRoleClient histoRoleClient = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT hrc.id, hrc.idclient, hrc.usr, hrc.idpdl, hrc.refpdl, hrc.idContrat, hrc.contrat, ");
                    sb.Append ("        hrc.adresspdl, hrc.prop, hrc.abonne, hrc.payeur, hrc.autres, hrc.nameProp, hrc.estPurementOnas ");
                    sb.Append (" FROM   v_port_historoleclients hrc ");
                    sb.Append (" WHERE  hrc.usr = :usr");
                    if (!string.IsNullOrEmpty(idContrat)) {
                        sb.Append (" AND  hrc.idContrat = :idContrat");
                    }
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("usr", login);
                    if (!string.IsNullOrEmpty(idContrat)) {
                        cmd.Parameters.Add ("idContrat", idContrat);
                    }
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            histoRoleClient = CreateFromReader (reader);
                            listHistoRoleClient.Add (histoRoleClient);
                        }
                    }
                }
            }
            return listHistoRoleClient;
        }

        public String GetNameProp (string login, long idContrat) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT hrc.nameProp ");
                    sb.Append (" FROM   v_port_historoleclients hrc ");
                    sb.Append (" WHERE  hrc.usr = :usr");
                    sb.Append (" AND  hrc.idContrat = :idContrat");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("usr", login);
                    cmd.Parameters.Add ("idContrat", idContrat);
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        if (reader.Read ()) {
                            return OutilData.GetStringFromReader (reader, "nameProp");
                        }
                    }
                }
            }
            return null;
        }

        private HistoRoleClient CreateFromReader (OracleDataReader reader) {
            return new HistoRoleClient {
                IdBase = OutilData.GetIntFromReader (reader, "id").ToString (),
                    IdClient = OutilData.GetIntFromReader (reader, "idclient").ToString (),
                    Usr = OutilData.GetStringFromReader (reader, "usr"),
                    IdPdl = OutilData.GetStringFromReader (reader, "idpdl"),
                    RefPdl = OutilData.GetStringFromReader (reader, "refpdl"),
                    IdContrat = OutilData.GetStringFromReader (reader, "idContrat"),
                    Contrat = OutilData.GetStringFromReader (reader, "contrat"),
                    AdressPdl = OutilData.GetStringFromReader (reader, "adresspdl"),
                    Prop = OutilData.GetIntFromReader (reader, "prop").ToString (),
                    Abonne = OutilData.GetIntFromReader (reader, "abonne").ToString (),
                    Payeur = OutilData.GetIntFromReader (reader, "payeur").ToString (),
                    Autres = OutilData.GetIntFromReader (reader, "autres").ToString (),
                    NameProp = OutilData.GetStringFromReader (reader, "nameProp"),
                    EstPurementOnas = OutilData.GetStringFromReader (reader, "estPurementOnas")
            };
        }
    }
}