using ObjetMetier.Synchronisation;
﻿using ObjetMetier;
using Oracle.ManagedDataAccess.Client;
using System;
using System.Collections.Generic;
using System.Text;

namespace GMF.GestionMetierGmf.Synchronisation
{
    public class GestionGmfTypePrestation
    {
        public List<TypesPrestation> ListTypesPrestationDepuisGmf()
        {
            List<TypesPrestation> listTypePr = new List<TypesPrestation>();
            TypesPrestation typesPrestation = null;
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    StringBuilder sb = new StringBuilder();
                    sb.Append(" SELECT tpr.id, tpr.codetypprt, tpr.libtypprt ");
                    sb.Append(" FROM   v_port_typeprestation tpr ");
                    cmd.CommandText = sb.ToString();
                    OracleDataReader reader = cmd.ExecuteReader();
                    using (reader)
                    {
                        while (reader.Read())
                        {
                            typesPrestation = new TypesPrestation
                            {
                                IdBase = OutilData.GetIntFromReader(reader, "id").ToString(),
                                CodeTypPrt = OutilData.GetStringFromReader(reader, "codetypprt"),
                                LibTypPrt = OutilData.GetStringFromReader(reader, "libtypprt")
                            };

                            listTypePr.Add(typesPrestation);
                        }
                    }
                }
            }
            return listTypePr;
        }
    }
}
