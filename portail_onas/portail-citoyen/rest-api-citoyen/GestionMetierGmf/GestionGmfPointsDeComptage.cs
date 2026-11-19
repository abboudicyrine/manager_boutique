using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf
{
    public class GestionGmfPointsDeComptage
    {
        public bool VerifiePdlOnas(String reference)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT spt.spt_id ");
                    sb.Append(" FROM   v_port_pdl_onas spt ");
                    sb.Append(" WHERE  trim(spt.spt_refe) = :reference ");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("reference", reference.Trim());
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
        public List<PointsDeComptage> ListPointsDeComptageDepuisGmf()
        {
            List<PointsDeComptage> listPointsDeComptage = new List<PointsDeComptage>();
            PointsDeComptage pointsDeComptage = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT pdl.id, pdl.reference, pdl.nameprop, pdl.adresse, pdl.etat, pdl.compteur, ");
                    sb.Append("        pdl.etatcpt, pdl.tournee, pdl.ordre, pdl.diffreleve, pdl.dateprochreleve  ");
                    sb.Append(" FROM   v_port_pointdecomptage pdl ");
                    cmd.CommandText = sb.ToString();
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            pointsDeComptage = CreateFromReader(reader);
                            listPointsDeComptage.Add(pointsDeComptage);
                        }
                    }
                }
            }
            return listPointsDeComptage;
        }

        public List<PointsDeComptage> ListPointsDeComptagesByUserDepuisGmf(string login, long idContrat)
        {
            List<PointsDeComptage> listPointsDeComptage = new List<PointsDeComptage>();
            PointsDeComptage pointsDeComptage = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT pdl.id, pdl.idContrat, pdl.reference, pdl.nameprop, pdl.adresse, pdl.etat, pdl.compteur, ");
                    sb.Append("        pdl.etatcpt, pdl.tournee, pdl.ordre, pdl.diffreleve, pdl.dateprochreleve, pdl.usr  ");
                    sb.Append(" FROM   v_port_pointdecomptage pdl ");
                    sb.Append(" WHERE  pdl.usr = :usr ");
                    if (idContrat > 0)
                    {
                        sb.Append(" AND  pdl.idContrat = :idContrat ");
                    }
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("usr", login);
                    if (idContrat > 0)
                    {
                        cmd.Parameters.Add("idContrat", idContrat);
                    }
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            pointsDeComptage = CreateFromReader(reader);
                            listPointsDeComptage.Add(pointsDeComptage);
                        }
                    }
                }
            }
            return listPointsDeComptage;
        }

        public PointsDeComptage CreateFromReader(OracleDataReader reader)
        {
            return new PointsDeComptage
            {
                IdBase = OutilData.GetIntFromReader(reader, "id").ToString(),
                IdContrat = OutilData.GetIntFromReader(reader, "idContrat").ToString(),
                Reference = OutilData.GetStringFromReader(reader, "reference"),
                NameProp = OutilData.GetStringFromReader(reader, "nameprop"),
                Adresse = OutilData.GetStringFromReader(reader, "adresse"),
                Etat = OutilData.GetStringFromReader(reader, "etat"),
                Compteur = OutilData.GetStringFromReader(reader, "compteur"),
                EtatCpt = OutilData.GetStringFromReader(reader, "etatcpt"),
                Tournee = OutilData.GetStringFromReader(reader, "tournee"),
                Ordre = OutilData.GetIntFromReader(reader, "ordre").ToString(),
                DiffReleve = OutilData.GetStringFromReader(reader, "diffreleve"),
                DateProchReleve = OutilData.GetStringFromReader(reader, "dateprochreleve"),
                Usr = OutilData.GetStringFromReader(reader, "usr")
            };
        }
    }
}