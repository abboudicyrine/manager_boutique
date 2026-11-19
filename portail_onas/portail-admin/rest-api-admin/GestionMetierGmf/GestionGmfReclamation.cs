using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using GMF.GestionMetierGmf;
using MongoDB.Bson;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GestionMetierGmf {
    public class GestionGmfReclamation {
        public void SynchroniserReclamation (string numLotSynchro, List<Reclamation> listReclamation) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    try {
                        String listReclamId = "";
                        String listMConId = "";
                        String listSagId = "";
                        String listSptId = "";
                        String listComment = "";
                        listReclamation.ForEach (r => {
                            listReclamId = listReclamId + r.Id.ToString () + ";";
                            listMConId = listMConId + r.IdTypPrt + ";";
                            listSagId = listSagId + r.IdAbn + ";";
                            listSptId = listSptId + r.IdPdl + ";";
                            listComment = listComment + (!String.IsNullOrEmpty (r.Commentaire) ? r.Commentaire.Replace (";", " ") : "") + ";";

                        });
                        con.Open ();
                        cmd.BindByName = true;
                        cmd.CommandText = " PK_PRTPRESTATION.SynchroniserReclamations ";
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.Parameters.Add ("p_num_lot", numLotSynchro);
                        cmd.Parameters.Add ("p_list_reclam_id", listReclamId);
                        cmd.Parameters.Add ("p_list_mcon_id", listMConId);
                        cmd.Parameters.Add ("p_list_sag_id", listSagId);
                        cmd.Parameters.Add ("p_list_spt_id", listSptId);
                        cmd.Parameters.Add ("p_list_comment", listComment);

                        cmd.ExecuteNonQuery ();
                    } catch (System.Exception ex) {
                        throw ex;
                    }

                }
            }
        }

        public List<Reclamation> ListReclamationSynchroniser (string numLotSynchro) {
            List<Reclamation> listReclam = new List<Reclamation> ();
            Reclamation reclam = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT rcl.reclam_id, rcl.con_id, rcl.msg ");
                    sb.Append (" FROM   prttmpreclamation rcl ");
                    sb.Append (" WHERE  rcl.num_lot = :numLot ");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("numLot", numLotSynchro);
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            reclam = new Reclamation {
                                Id = new ObjectId (OutilData.GetStringFromReader (reader, "reclam_id")),
                                IdBase = OutilData.GetIntFromReader (reader, "con_id").ToString (),
                                MessageSynchro = OutilData.GetStringFromReader (reader, "msg")
                            };
                            listReclam.Add (reclam);
                        }
                    }
                }
            }
            return listReclam;
        }

        public void DeleteReclamationFromTmpByLot (string numLotSynchro) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" DELETE ");
                    sb.Append (" FROM   prttmpreclamation rcl ");
                    sb.Append (" WHERE  rcl.num_lot = :numLot ");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("numLot", numLotSynchro);
                    cmd.ExecuteNonQuery ();
                }
            }
        }

        public string GetRefAbn(int idAbn)
        {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT sag.sag_refe ");
                    sb.Append (" FROM   agrserviceagr sag ");
                    sb.Append (" WHERE  sag.sag_id = :sagId ");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("sagId", idAbn);
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        if (reader.Read ()) {
                            return OutilData.GetStringFromReader (reader, "sag_refe");
                        }
                    }
                }
            }
            return null;
        }
    }
}