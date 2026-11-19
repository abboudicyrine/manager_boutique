using System;
using System.Data;
using System.Diagnostics;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier.PaiementDevis;
using ObjetMetier.PaiementDevis;
using Oracle.ManagedDataAccess.Client;
using Oracle.ManagedDataAccess.Types;

namespace GMF.GestionMetierGmf.PaiementDevis
{
    /// <summary>
    /// Service d'intégration avec le SIC Oracle pour le calcul de facilité de paiement.
    /// Exécute la procédure stockée officielle PK_FACILITE_PAIEMENT.proc_calcul_amortissement.
    /// </summary>
    public class GestionGmfFacilitePaiement : IGestionGmfFacilitePaiement
    {
        public GestionGmfFacilitePaiement()
        {
        }

        public async Task<GmfCalculAmortissementResult> CalculerAmortissementAsync(
            decimal montantFacture,
            decimal montantPremierVersement,
            int nombreAnnees,
            CancellationToken cancellationToken = default)
        {
            try
            {
                using (var con = new OracleConnection(OutilData.ConnectionString))
                {
                    await con.OpenAsync(cancellationToken);
                    using (var cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandType = CommandType.StoredProcedure;
                        cmd.CommandText = "PK_FACILITE_PAIEMENT.proc_calcul_amortissement";

                        var pMntFacture = new OracleParameter("p_mnt_facture", OracleDbType.Decimal, ParameterDirection.InputOutput)
                        {
                            Value = montantFacture
                        };
                        var pMntPremVers = new OracleParameter("p_mnt_prem_vers", OracleDbType.Decimal, ParameterDirection.InputOutput)
                        {
                            Value = montantPremierVersement
                        };
                        var pNbrAnnee = new OracleParameter("p_nbr_annee", OracleDbType.Decimal, ParameterDirection.InputOutput)
                        {
                            Value = (decimal)nombreAnnees
                        };
                        var pMontantCredit = new OracleParameter("p_montant_credit", OracleDbType.Decimal, ParameterDirection.Output);
                        var pMntCapital = new OracleParameter("p_mnt_capital", OracleDbType.Decimal, ParameterDirection.Output);
                        var pMntInteret = new OracleParameter("p_mnt_interet", OracleDbType.Decimal, ParameterDirection.Output);
                        var pNbrEche = new OracleParameter("p_nbr_eche", OracleDbType.Decimal, ParameterDirection.Output);

                        cmd.Parameters.Add(pMntFacture);
                        cmd.Parameters.Add(pMntPremVers);
                        cmd.Parameters.Add(pNbrAnnee);
                        cmd.Parameters.Add(pMontantCredit);
                        cmd.Parameters.Add(pMntCapital);
                        cmd.Parameters.Add(pMntInteret);
                        cmd.Parameters.Add(pNbrEche);

                        await cmd.ExecuteNonQueryAsync(cancellationToken);

                        var result = new GmfCalculAmortissementResult
                        {
                            MontantFacture = ConvertOracleDecimalToDecimal(pMntFacture.Value, montantFacture),
                            MontantPremierVersement = ConvertOracleDecimalToDecimal(pMntPremVers.Value, montantPremierVersement),
                            NombreAnnees = ConvertOracleDecimalToInt(pNbrAnnee.Value, nombreAnnees),
                            MontantCredit = ConvertOracleDecimalToDecimal(pMontantCredit.Value),
                            MontantCapital = ConvertOracleDecimalToDecimal(pMntCapital.Value),
                            MontantInteret = ConvertOracleDecimalToDecimal(pMntInteret.Value),
                            NombreEcheances = ConvertOracleDecimalToInt(pNbrEche.Value)
                        };

                        Trace.WriteLine($"[GMF SIC proc_calcul_amortissement] MontantFacture={result.MontantFacture:F3}, MontantPremierVersement={result.MontantPremierVersement:F3}, NombreAnnees={result.NombreAnnees}, MontantCredit={result.MontantCredit:F3}, MontantCapital={result.MontantCapital:F3}, MontantInteret={result.MontantInteret:F3}, NombreEcheances={result.NombreEcheances}");

                        return result;
                    }
                }
            }
            catch (OracleException oex)
            {
                Trace.WriteLine($"[GMF Oracle Error] PK_FACILITE_PAIEMENT.proc_calcul_amortissement failed. Code={oex.Number}, Message={oex.Message}");
                throw new InvalidOperationException("Le calcul de la facilité de paiement est temporairement indisponible.", oex);
            }
            catch (Exception ex) when (!(ex is InvalidOperationException))
            {
                Trace.WriteLine($"[GMF System Error] PK_FACILITE_PAIEMENT.proc_calcul_amortissement failed. Message={ex.Message}");
                throw new InvalidOperationException("Le calcul de la facilité de paiement est temporairement indisponible.", ex);
            }
        }

        private static decimal ConvertOracleDecimalToDecimal(object paramValue, decimal defaultValue = 0m)
        {
            if (paramValue == null || paramValue == DBNull.Value) return defaultValue;

            if (paramValue is OracleDecimal oracleDecimal)
            {
                return oracleDecimal.IsNull ? defaultValue : oracleDecimal.Value;
            }

            if (paramValue is decimal dec)
            {
                return dec;
            }

            if (paramValue is IConvertible)
            {
                return Convert.ToDecimal(paramValue, CultureInfo.InvariantCulture);
            }

            return defaultValue;
        }

        private static int ConvertOracleDecimalToInt(object paramValue, int defaultValue = 0)
        {
            if (paramValue == null || paramValue == DBNull.Value) return defaultValue;

            if (paramValue is OracleDecimal oracleDecimal)
            {
                return oracleDecimal.IsNull ? defaultValue : oracleDecimal.ToInt32();
            }

            if (paramValue is int i)
            {
                return i;
            }

            if (paramValue is IConvertible)
            {
                return Convert.ToInt32(paramValue, CultureInfo.InvariantCulture);
            }

            return defaultValue;
        }
    }
}
