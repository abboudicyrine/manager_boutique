using System;
using System.Data;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using Oracle.ManagedDataAccess.Client;
using GestionMetier.Models;

namespace GMF.GestionMetierGmf
{
    public class GestionGmfBranchement
    {
        private readonly ILogger<GestionGmfBranchement> _logger;
        private readonly bool _enableDevPrestationMock;

        public GestionGmfBranchement(
            ILogger<GestionGmfBranchement> logger,
            IConfiguration configuration)
        {
            _logger = logger;
            var sicOptionsSection = configuration.GetSection("SicOptions");
            if (sicOptionsSection.Exists())
            {
                bool.TryParse(sicOptionsSection["EnableDevPrestationMock"], out _enableDevPrestationMock);
            }
        }

        public virtual async Task<SicPrestationVerificationResult> VerifierPrestationAsync(
            long numeroPrestation,
            string codeArrondissement,
            CancellationToken cancellationToken = default)
        {
            if (_enableDevPrestationMock)
            {
                _logger.LogWarning("DEV ONLY: SIC prestation mock is enabled. Do not use in production.");

                var isValid = (numeroPrestation == 777777 && codeArrondissement == "211500");

                return new SicPrestationVerificationResult
                {
                    IsValid = isValid,
                    OracleResult = isValid ? 1 : 0
                };
            }


            // Real Oracle implementation using OutilData.ConnectionString
            string baseConnString = OutilData.ConnectionString;
            var connBuilder = new OracleConnectionStringBuilder(baseConnString)
            {
                ConnectionTimeout = 5
            };

            try
            {
                using (var connection = new OracleConnection(connBuilder.ConnectionString))
                {
                    using (var command = connection.CreateCommand())
                    {
                        await connection.OpenAsync(cancellationToken);

                        command.CommandText = "SELECT VERIFIER_PRESTATION(:p_dos_id, :p_org_code) FROM DUAL";
                        command.CommandType = CommandType.Text;
                        command.BindByName = true;
                        command.CommandTimeout = 5;

                        command.Parameters.Add(new OracleParameter
                        {
                            ParameterName = "p_dos_id",
                            OracleDbType = OracleDbType.Int64,
                            Value = numeroPrestation
                        });

                        command.Parameters.Add(new OracleParameter
                        {
                            ParameterName = "p_org_code",
                            OracleDbType = OracleDbType.Varchar2,
                            Value = codeArrondissement ?? string.Empty
                        });

                        var resultObj = await command.ExecuteScalarAsync(cancellationToken);

                        if (resultObj != null && resultObj != DBNull.Value)
                        {
                            int resultValue = Convert.ToInt32(resultObj);
                            _logger.LogInformation("VERIFIER_PRESTATION returned {ResultValue} for prestation {Prestation} and arrondissement {Arrondissement}",
                                resultValue, numeroPrestation, codeArrondissement);

                            return new SicPrestationVerificationResult
                            {
                                IsValid = (resultValue == 1),
                                OracleResult = resultValue
                            };
                        }

                        return new SicPrestationVerificationResult
                        {
                            IsValid = false,
                            OracleResult = 0
                        };
                    }
                }
            }
            catch (OracleException oex) when (oex.Number == -2)
            {
                _logger.LogError(oex, "Oracle Timeout occurred during verification of prestation {Prestation}", numeroPrestation);
                throw new TimeoutException("La connexion à la base SIC a expiré.", oex);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Oracle Connection failure occurred during verification of prestation {Prestation}", numeroPrestation);
                throw;
            }
        }
    }
}
