using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf {
    public class GestionGmfUtilisateur {
        public List<Utilisateur> ListUtilisateurDepuisGmf () {
            List<Utilisateur> listUser = new List<Utilisateur> ();
            Utilisateur user = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT usr.pus_id, usr.pus_reference, usr.pus_login, usr.pus_password, usr.pus_fname, usr.pus_lname,  ");
                    sb.Append ("        usr.pus_adress, usr.pus_tel, usr.pus_status, usr.pus_name,usr.pus_tpi,usr.pus_npi,usr.pus_credt ");
                    sb.Append (" FROM   v_port_utilisateur usr ");
                    cmd.CommandText = sb.ToString ();
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            user = new Utilisateur {
                                IdBase = OutilData.GetIntFromReader (reader, "pus_id").ToString (),
                                Reference = OutilData.GetStringFromReader (reader, "pus_reference"),
                                Login = OutilData.GetStringFromReader (reader, "pus_login"),
                                Mdp = OutilData.GetStringFromReader (reader, "pus_password"),
                                FName = OutilData.GetStringFromReader (reader, "pus_fname"),
                                LName = OutilData.GetStringFromReader (reader, "pus_lname"),
                                Adress = OutilData.GetStringFromReader (reader, "pus_adress"),
                                TelPro = OutilData.GetStringFromReader (reader, "pus_tel"),
                                Statut = OutilData.GetIntFromReader (reader, "pus_status").ToString (),
                                Name = OutilData.GetStringFromReader (reader, "pus_name"),
                                TypePieceIdentite = OutilData.GetStringFromReader (reader, "pus_tpi"),
                                NumPieceIdentite = OutilData.GetStringFromReader (reader, "pus_npi"),
                                DateCreation = OutilData.GetDateTimeNullableFromReader (reader, "pus_credt")?.ToString("dd/MM/yyyy HH:mm"),
                            };

                            listUser.Add (user);
                        }
                    }
                }
            }
            return listUser;
        }

        public List<Utilisateur> ListUtilisateurByUserDepuisGmf (string login) {
            List<Utilisateur> listUser = new List<Utilisateur> ();
            Utilisateur user = null;
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT usr.pus_id, usr.pus_reference, usr.pus_login, usr.pus_password, usr.pus_fname, usr.pus_lname,  ");
                    sb.Append ("        usr.pus_adress, usr.pus_tel, usr.pus_status, usr.pus_name, usr.pus_tpi, usr.pus_npi, usr.pus_credt");
                    sb.Append (" FROM   v_port_utilisateur usr ");
                    sb.Append (" WHERE  lower(usr.pus_login) = :login ");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("login", login.ToLower());
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        while (reader.Read ()) {
                            user = new Utilisateur {
                                IdBase = OutilData.GetIntFromReader (reader, "pus_id").ToString (),
                                Reference = OutilData.GetStringFromReader (reader, "pus_reference"),
                                Login = OutilData.GetStringFromReader (reader, "pus_login"),
                                Mdp = OutilData.GetStringFromReader (reader, "pus_password"),
                                FName = OutilData.GetStringFromReader (reader, "pus_fname"),
                                LName = OutilData.GetStringFromReader (reader, "pus_lname"),
                                Adress = OutilData.GetStringFromReader (reader, "pus_adress"),
                                TelPro = OutilData.GetStringFromReader (reader, "pus_tel"),
                                Statut = OutilData.GetIntFromReader (reader, "pus_status").ToString (),
                                Name = OutilData.GetStringFromReader (reader, "pus_name"),
                                TypePieceIdentite = OutilData.GetStringFromReader (reader, "pus_tpi"),
                                NumPieceIdentite = OutilData.GetStringFromReader (reader, "pus_npi"),
                                DateCreation = OutilData.GetDateTimeNullableFromReader (reader, "pus_credt")?.ToString("dd/MM/yyyy HH:mm")
                            };

                            listUser.Add (user);
                        }
                    }
                }
            }
            return listUser;
        }

        public bool ExistUser (Utilisateur utilisateur) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" SELECT usr.pus_id ");
                    sb.Append (" FROM   prtuser usr ");
                    sb.Append (" WHERE  lower(usr.pus_login) = :usr ");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("usr", utilisateur.Login.ToLower());
                    OracleDataReader reader = cmd.ExecuteReader ();
                    using (reader) {
                        if (reader.Read ()) {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public void CreateUtilisateur (Utilisateur utilisateur) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    cmd.CommandText = " PK_PRTUSER.AddFromWeb ";
                    cmd.CommandType = CommandType.StoredProcedure;
                    OracleParameter pusId = new OracleParameter ("p_pus_id", OracleDbType.Int32, ParameterDirection.Output);
                    cmd.Parameters.Add (pusId);
                    cmd.Parameters.Add ("p_pus_reference", utilisateur.Reference);
                    cmd.Parameters.Add ("p_pus_login", utilisateur.Login);
                    cmd.Parameters.Add ("p_pus_password", utilisateur.Mdp);
                    cmd.Parameters.Add ("p_pus_fname", utilisateur.FName);
                    cmd.Parameters.Add ("p_pus_lname", utilisateur.LName);
                    cmd.Parameters.Add ("p_pus_adress", utilisateur.Adress);
                    cmd.Parameters.Add ("p_pus_tel", utilisateur.TelPers);
                    cmd.Parameters.Add ("p_pus_status", Convert.ToInt32 (utilisateur.Statut));
                    cmd.ExecuteNonQuery ();
                    utilisateur.IdBase = pusId.Value.ToString ();
                }
            }
        }

        public void AffectContratToUser (string idBase, int sagId) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    cmd.CommandText = " PK_PRTUSERPDL.AddFromWeb ";
                    cmd.CommandType = CommandType.StoredProcedure;
                    OracleParameter pupId = new OracleParameter ("p_pup_id", OracleDbType.Int32, ParameterDirection.Output);
                    cmd.Parameters.Add (pupId);
                    cmd.Parameters.Add ("p_pus_id", Convert.ToInt32 (idBase));
                    cmd.Parameters.Add ("p_sag_id", sagId);
                    cmd.ExecuteNonQuery ();
                }
            }
        }

        public void DeleteaAffectationContratToUser (HistoRoleClient histoRoleClient) {
            using (OracleConnection con = new OracleConnection (OutilData.ConnectionString)) {
                using (OracleCommand cmd = con.CreateCommand ()) {
                    con.Open ();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder ();
                    sb.Append (" DELETE FROM prtuserpdl ");
                    sb.Append (" WHERE  pup_id in (SELECT pup_id ");
                    sb.Append ("                   FROM   prtuser pus, ");
                    sb.Append ("                          prtuserpdl pup ");
                    sb.Append ("                   WHERE  pup.sag_id = :sagId ");
                    sb.Append ("                   AND    pup.pus_id = pus.pus_id ");
                    sb.Append ("                   AND    pus.pus_login = :login ) ");
                    cmd.CommandText = sb.ToString ();
                    cmd.Parameters.Add ("sagId", histoRoleClient.IdContrat);
                    cmd.Parameters.Add ("login", histoRoleClient.Usr);
                    cmd.ExecuteNonQuery ();
                }
            }
        }
    }
}