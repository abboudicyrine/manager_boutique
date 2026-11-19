using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf
{
    public class GestionGmfEncaissement
    {
        public void AddEncaissement(Encaissement encaissement)
        {
            using (OracleConnection con = new OracleConnection(OutilData.ConnectionString))
            {
                using (OracleCommand cmd = con.CreateCommand())
                {
                    con.Open();
                    cmd.BindByName = true;
                    cmd.CommandText = " PK_PRTPAYEMENT.EncaissementWeb ";
                    cmd.CommandType = CommandType.StoredProcedure;
                    OracleParameter cshId = new OracleParameter("p_csh_id", OracleDbType.Int32, ParameterDirection.Output);
                    cmd.Parameters.Add(cshId);
                    cmd.Parameters.Add("p_list_deb_id", encaissement.ListFacture);
                    cmd.Parameters.Add("p_list_deb_amount", encaissement.ListNetAPayer);
                    cmd.Parameters.Add("p_date", Convert.ToDateTime(encaissement.DateEnc, CultureInfo.GetCultureInfo("fr")));
                    Double mnt = Convert.ToDouble(encaissement.Montant.Replace('.', ','), CultureInfo.GetCultureInfo("fr"));
                    cmd.Parameters.Add("p_montant", mnt);
                    cmd.Parameters.Add("p_autorisation", !String.IsNullOrEmpty(encaissement.Autorisation) ? encaissement.Autorisation : encaissement.ExternalOrderId);
                    if (encaissement.Type == "PTT")
                    {
                        cmd.Parameters.Add("p_type", encaissement.Type);
                    }
                    cmd.ExecuteNonQuery();
                    try
                    {
                        decimal idEncSic = Convert.ToDecimal(cshId.Value.ToString());
                        encaissement.IdBase = cshId.Value.ToString();
                    }
                    catch (Exception ex)
                    {
                        encaissement.IdBase = null;
                        encaissement.MessageErreur = ex.Message;
                    }

                }
            }
        }
    }
}