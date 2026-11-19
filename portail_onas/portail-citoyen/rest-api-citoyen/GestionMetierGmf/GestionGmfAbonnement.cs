using System;
using System.Collections.Generic;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf
{
    public class GestionGmfAbonnement
    {
        public List<Abonnement> ListAbonnementDepuisGmf()
        {
            List<Abonnement> listAbn = new List<Abonnement>();
            Abonnement abn = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT abn.id, abn.idpdl, abn.reference, abn.soldeabn, abn.nameabonne, abn.namepayeur, abn.datedebut, ");
                    sb.Append("        abn.datefin, abn.groupfact, abn.offretype, abn.datederfact, abn.dateprochfact, abn.dateprochrel, ");
                    sb.Append("        abn.modpaie, abn.etaprelance ");
                    sb.Append(" FROM   v_port_abonnement abn ");
                    cmd.CommandText = sb.ToString();
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            abn = CreateFromReader(reader);
                            listAbn.Add(abn);
                        }
                    }
                }
            }
            return listAbn;
        }

        public List<Abonnement> ListAbonnementByUserDepuisGmf(string login, long idContrat)
        {
            List<Abonnement> listAbn = new List<Abonnement>();
            Abonnement abn = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT abn.id, abn.idpdl, abn.reference, abn.soldeabn, abn.nameabonne, abn.namepayeur, abn.datedebut, ");
                    sb.Append("        abn.datefin, abn.groupfact, abn.offretype, abn.datederfact, abn.dateprochfact, abn.dateprochrel, ");
                    sb.Append("        abn.modpaie, abn.etaprelance, abn.usr ");
                    sb.Append(" FROM   v_port_abonnement abn ");
                    sb.Append(" WHERE  abn.usr = :usr ");
                    if (idContrat > 0)
                    {
                        sb.Append(" AND  abn.id = :idSag ");
                    }
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("usr", login);
                    if (idContrat > 0)
                    {
                        cmd.Parameters.Add("idSag", idContrat);
                    }
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            abn = CreateFromReader(reader);
                            listAbn.Add(abn);
                        }
                    }
                }
            }
            return listAbn;
        }

        private Abonnement CreateFromReader(OracleDataReader reader)
        {
            return new Abonnement
            {
                IdBase = OutilData.GetIntFromReader(reader, "id").ToString(),
                IdPdl = OutilData.GetIntFromReader(reader, "idpdl").ToString(),
                Reference = OutilData.GetStringFromReader(reader, "reference"),
                SoldeAbn = OutilData.GetDoubleFromReader(reader, "soldeabn").ToString(),
                NameAbonne = OutilData.GetStringFromReader(reader, "nameabonne"),
                NamePayeur = OutilData.GetStringFromReader(reader, "namepayeur"),
                DateDebut = OutilData.GetDateTimeFromReader(reader, "datedebut").ToShortDateString(),
                DateFin = OutilData.GetDateTimeNullableFromReader(reader, "datefin") != null ?
                    OutilData.GetDateTimeNullableFromReader(reader, "datefin").Value.ToShortDateString() :
                    "--/--/----",
                GroupFact = OutilData.GetStringFromReader(reader, "groupfact"),
                OffreType = OutilData.GetStringFromReader(reader, "offretype"),
                DateDerFact = OutilData.GetDateTimeNullableFromReader(reader, "datederfact") != null ?
                    OutilData.GetDateTimeNullableFromReader(reader, "datederfact").Value.ToShortDateString() :
                    "--/--/----",
                DateProchFact = OutilData.GetDateTimeNullableFromReader(reader, "dateprochfact") != null ?
                    OutilData.GetDateTimeNullableFromReader(reader, "dateprochfact").Value.ToShortDateString() :
                    "--/--/----",
                DateProchRel = OutilData.GetDateTimeNullableFromReader(reader, "dateprochrel") != null ?
                    OutilData.GetDateTimeNullableFromReader(reader, "dateprochrel").Value.ToShortDateString() :
                    "--/--/----",
                ModPaie = OutilData.GetStringFromReader(reader, "modpaie"),
                EtapRelance = OutilData.GetStringFromReader(reader, "etaprelance"),
                Usr = OutilData.GetStringFromReader(reader, "usr")
            };
        }

        public Abonnement ExistContrat(HistoRoleClient histoRoleClient)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT sag.spt_id, sag.sag_id, sag.type_onas");
                    sb.Append(" FROM   V_PORT_EXISTS_ABONNEMENT sag ");
                    sb.Append(" WHERE  sag.sag_refe = :sagrefe ");
                    sb.Append(" AND    sag.type_onas = :typeOnas ");
                    cmd.CommandText = sb.ToString();
                    cmd.Parameters.Add("sagrefe", histoRoleClient.Contrat);
                    cmd.Parameters.Add("typeOnas", histoRoleClient.TypeReference);
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        if (reader.Read())
                        {
                            return new Abonnement
                            {
                                IdBase = OutilData.GetStringFromReader(reader, "sag_id"),
                                IdPdl = OutilData.GetStringFromReader(reader, "spt_id"),
                                Reference = histoRoleClient.Contrat,
                                estOnas = OutilData.GetStringFromReader(reader, "type_onas")
                            };
                        }
                    }
                }
            }
            return null;
        }
    }
}