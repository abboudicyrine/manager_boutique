using System;
using System.Collections.Generic;
using System.Data;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf
{
    public class GestionGmfUtilisateur
    {
        public List<Utilisateur> ListUtilisateurDepuisGmf()
        {
            List<Utilisateur> listUser = new List<Utilisateur>();
            Utilisateur user = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT usr.pus_id, usr.pus_reference, usr.pus_login, usr.pus_password, usr.pus_fname,usr.pus_lname ");
                    sb.Append("        usr.pus_adress, usr.pus_tel, usr.pus_status,usr.pus_name");
                    sb.Append(" FROM   v_port_utilisateur usr ");
                    cmd.CommandText = sb.ToString();
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            user = new Utilisateur
                            {
                                IdBase = OutilData.GetIntFromReader(reader, "pus_id").ToString(),
                                Reference = OutilData.GetStringFromReader(reader, "pus_reference"),
                                Login = OutilData.GetStringFromReader(reader, "pus_login"),
                                Mdp = OutilData.GetStringFromReader(reader, "pus_password"),
                                FName = OutilData.GetStringFromReader(reader, "pus_fname"),
                                LName = OutilData.GetStringFromReader(reader, "pus_lname"),
                                Adress = OutilData.GetStringFromReader(reader, "pus_adress"),
                                TelPro = OutilData.GetStringFromReader(reader, "pus_tel"),
                                Statut = OutilData.GetIntFromReader(reader, "pus_status").ToString(),
                                Name = OutilData.GetStringFromReader(reader, "pus_name"),

                            };

                            listUser.Add(user);
                        }
                    }
                }
            }
            return listUser;
        }

        public bool ExistUser(Utilisateur utilisateur)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT usr.pus_id ");
                    sb.Append(" FROM   prtuser usr ");
                    sb.Append(" WHERE  lower(usr.pus_login) = :usr ");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("usr", utilisateur.Login.ToLower());
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        if (reader.Read())
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public bool ExistCodeOnas(Utilisateur utilisateur)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT usr.pus_id ");
                    sb.Append(" FROM   prtuser usr ");
                    sb.Append(" WHERE  lower(trim(usr.pus_codeonas)) = :codeOnas ");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("codeOnas", utilisateur.CodeOnas.Trim());
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        if (reader.Read())
                        {
                            return true;
                        }
                    }
                }
            }
            return false;
        }

        public void AffectContratToUser(string idBase, Abonnement abn)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    cmd.CommandText = " PK_PRTUSERPDL.AddFromWeb ";
                    cmd.CommandType = CommandType.StoredProcedure;
                    OracleParameter pupId = new OracleParameter("p_pup_id", OracleDbType.Int32, ParameterDirection.Output);
                    cmd.Parameters.Add(pupId);
                    cmd.Parameters.Add("p_pus_id", Convert.ToInt32(idBase));
                    cmd.Parameters.Add("p_sag_id", null);
                    cmd.Parameters.Add("p_sag_refe_sonede", abn.estOnas.Equals("0") ? abn.Reference : null);
                    cmd.Parameters.Add("p_par_refe", abn.estOnas.Equals("1") ? abn.Reference : null);

                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void AffectPdlOnasToUser(Utilisateur utilisateur)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    cmd.CommandText = " PK_PRTUSERPDL.AddPdlsOnasFromWeb ";
                    cmd.CommandType = CommandType.StoredProcedure;
                    cmd.Parameters.Add("p_pus_id", Convert.ToInt32(utilisateur.IdBase));
                    cmd.Parameters.Add("p_type_piece", utilisateur.TypePieceIdentite);
                    cmd.Parameters.Add("p_num_piece", utilisateur.NumPieceIdentite);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteaAffectationContratToUser(HistoRoleClient histoRoleClient)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" DELETE FROM prtuserpdl ");
                    sb.Append(" WHERE  pup_id in (SELECT pup_id ");
                    sb.Append("                   FROM   prtuser pus, ");
                    sb.Append("                          prtuserpdl pup ");
                    sb.Append("                   WHERE  pup.pup_id = :pupId ");
                    sb.Append("                   AND    pup.pus_id = pus.pus_id ");
                    sb.Append("                   AND    pus.pus_login = :login ) ");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("pupId", histoRoleClient.IdBase);
                    cmd.Parameters.Add("login", histoRoleClient.Usr);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public int GetIdBaseByLogin(string login)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT usr.pus_id ");
                    sb.Append(" FROM   prtuser usr ");
                    sb.Append(" WHERE  lower(usr.pus_login) = :usr ");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("usr", login.ToLower());
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        if (reader.Read())
                        {
                            return OutilData.GetIntFromReader(reader, "pus_id");
                        }
                    }
                }
            }
            return -1;
        }

        public void AddUserUnitaire(Utilisateur utilisateur)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" INSERT INTO PRTUSER SELECT seq_prtuser.nextval, :reference, :login, :passwd, :prenom, :nom, :adresse, :tel, :statut, sysdate,:codeOnas, :tpi, :npi,:full_name FROM dual");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("reference", utilisateur.NumPieceIdentite);
                    cmd.Parameters.Add("login", utilisateur.Login.Trim().ToLower());
                    cmd.Parameters.Add("passwd", utilisateur.Mdp);
                    cmd.Parameters.Add("nom", utilisateur.LName);
                    cmd.Parameters.Add("prenom", utilisateur.FName);
                    cmd.Parameters.Add("adresse", utilisateur.Adress);
                    cmd.Parameters.Add("tel", utilisateur.TelPro);
                    cmd.Parameters.Add("statut", utilisateur.Statut);
                    cmd.Parameters.Add("codeOnas", "-");
                    cmd.Parameters.Add("tpi", utilisateur.TypePieceIdentite);
                    cmd.Parameters.Add("npi", utilisateur.NumPieceIdentite);
                    cmd.Parameters.Add("full_name", utilisateur.Name);
                    cmd.ExecuteNonQuery();
                }
            }
        }

        public void DeleteUserUnitaire(Utilisateur utilisateur)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" DELETE FROM PRTUSER WHERE pus_login = :login");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("login", utilisateur.Login.ToLower());
                    cmd.ExecuteNonQuery();
                }
            }
        }
    }
}