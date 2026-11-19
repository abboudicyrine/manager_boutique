using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf
{
    public class GestionGmfHistoReclamation
    {
        public List<HistoReclamation> ListReclamationDepuisGmf()
        {
            List<HistoReclamation> listHistoReclamation = new List<HistoReclamation>();
            HistoReclamation histoReclamation = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();

                    sb.Append(" SELECT ctc.id, ctc.idclient, ctc.usr, ctc.idpdl, ctc.contrat, ctc.type, ctc.numero, ");
                    sb.Append("        ctc.objet, ctc.datecreation, ctc.datecloture, ctc.etapeencours, ctc.rendezvous, ");
                    sb.Append("        ctc.commentaire, ctc.etat ");
                    sb.Append(" FROM   v_port_contact ctc ");

                    cmd.CommandText = sb.ToString();
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            histoReclamation = CreateFrmReader(reader);
                            listHistoReclamation.Add(histoReclamation);
                        }
                    }
                }
            }
            return listHistoReclamation;
        }

        public List<HistoReclamation> ListReclamationByUserDepuisGmf(string login, string idPdl)
        {
            List<HistoReclamation> listHistoReclamation = new List<HistoReclamation>();
            HistoReclamation histoReclamation = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();

                    sb.Append(" SELECT ctc.id, ctc.idclient, ctc.usr, ctc.idpdl, ctc.contrat, ctc.type, ctc.numero, ");
                    sb.Append("        ctc.objet, ctc.datecreation, ctc.datecloture, ctc.etapeencours, ctc.rendezvous, ");
                    sb.Append("        ctc.commentaire, ctc.etat ");
                    sb.Append(" FROM   v_port_contact ctc ");
                    sb.Append(" WHERE  ctc.usr = :usr ");
                    if (!string.IsNullOrEmpty(idPdl))
                    {
                        sb.Append(" AND  ctc.idPdl = :idPdl ");
                    }
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("usr", login);
                    if (!string.IsNullOrEmpty(idPdl))
                    {
                        cmd.Parameters.Add("idPdl", idPdl);
                    }
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            histoReclamation = CreateFrmReader(reader);
                            listHistoReclamation.Add(histoReclamation);
                        }
                    }
                }
            }
            return listHistoReclamation;
        }

        private HistoReclamation CreateFrmReader(OracleDataReader reader)
        {
            return new HistoReclamation
            {
                IdBase = OutilData.GetIntFromReader(reader, "id").ToString(),
                IdClient = OutilData.GetIntFromReader(reader, "idclient").ToString(),
                Usr = OutilData.GetStringFromReader(reader, "usr"),
                IdPdl = OutilData.GetIntFromReader(reader, "idpdl").ToString(),
                Contrat = OutilData.GetStringFromReader(reader, "contrat"),
                Type = OutilData.GetStringFromReader(reader, "type"),
                Numero = OutilData.GetStringFromReader(reader, "numero"),
                Objet = OutilData.GetStringFromReader(reader, "objet"),
                Datecreation = OutilData.GetDateTimeFromReader(reader, "datecreation").ToShortDateString(),
                Datecloture = OutilData.GetDateTimeNullableFromReader(reader, "datecloture") != null ?
                    OutilData.GetDateTimeNullableFromReader(reader, "datecloture").Value.ToShortDateString() :
                    "--/--/----",
                Etapeencours = OutilData.GetStringFromReader(reader, "etapeencours"),
                Commentaire = OutilData.GetStringFromReader(reader, "commentaire"),
                Etat = OutilData.GetIntFromReader(reader, "etat").ToString()
            };
        }
    }
}