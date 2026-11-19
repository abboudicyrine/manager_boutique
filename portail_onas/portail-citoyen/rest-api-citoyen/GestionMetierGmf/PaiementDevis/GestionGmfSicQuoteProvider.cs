using ObjetMetier;
using ObjetMetier.PaiementDevis;
using IGestionMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.Data;
using System.Data.Common;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using IGestionMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf.PaiementDevis
{
    public class GestionGmfSicQuoteProvider : ISicQuoteProvider
    {
        public async Task<List<SicQuoteContextResult>> GetQuotesAsync(
            string prestationNumber,
            CancellationToken cancellationToken = default)
        {
            var results = new List<SicQuoteContextResult>();
            if (string.IsNullOrEmpty(prestationNumber))
            {
                return results;
            }

            // Build connection string with custom timeout to avoid hanging threads
            string baseConnString = OutilData.ConnectionString;
            var connBuilder = new OracleConnectionStringBuilder(baseConnString)
            {
                ConnectionTimeout = 5 // Limit connection timeout to 5 seconds
            };

            try
            {
                using (OracleConnection con = new OracleConnection(connBuilder.ConnectionString))
                {
                    await con.OpenAsync(cancellationToken);
                    using (OracleCommand cmd = con.CreateCommand())
                    {
                        cmd.BindByName = true;
                        cmd.CommandTimeout = 5;

                        // TODO SIC VIEW CONTRACT - à finaliser après livraison de la vue par Hassen.
                        // La requête ci-dessous cible une vue standardisée.
                        StringBuilder sb = new StringBuilder();
                        sb.Append(" select q.numero_prestation, ");
                        sb.Append("        q.numero_demande, ");
                        sb.Append("        q.id_devis, ");
                        sb.Append("        q.type_devis, ");
                        sb.Append("        q.montant_ttc, ");
                        sb.Append("        q.devise, ");
                        sb.Append("        q.date_generation, ");
                        sb.Append("        q.date_expiration, ");
                        sb.Append("        q.statut_devis, ");
                        sb.Append("        q.pdf_reference, ");
                        sb.Append("        q.categorie_client, ");
                        sb.Append("        q.client_sonede, ");
                        sb.Append("        q.eligible_facilite, ");
                        sb.Append("        q.montant_min_premier_versement, ");
                        sb.Append("        q.taux_interet, ");
                        sb.Append("        q.validated_by_office, ");
                        sb.Append("        q.date_validation_office ");
                        sb.Append(" from v_port_paiement_devis q ");
                        sb.Append(" where trim(q.numero_prestation) = :prestation ");

                        cmd.CommandText = sb.ToString();
                        cmd.Parameters.Add("prestation", prestationNumber.Trim());

                        using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                        {
                            while (await reader.ReadAsync(cancellationToken))
                            {
                                results.Add(MapFromReader(reader));
                            }
                        }
                    }
                }
            }
            catch (OracleException oex)
            {
                System.Diagnostics.Trace.WriteLine($"[GMF Oracle Error] Code: {oex.Number}, Message: {oex.Message}");
                // In production, we log the database exception but don't crash, returning what we have or throwing a controlled exception
                throw new InvalidOperationException("Service SIC momentanément indisponible.", oex);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"[GMF System Error] Message: {ex.Message}");
                throw new InvalidOperationException("Service SIC momentanément indisponible.", ex);
            }

            return results;
        }

        private SicQuoteContextResult MapFromReader(DbDataReader reader)
        {
            return new SicQuoteContextResult
            {
                NumeroPrestation = OutilData.GetStringFromReader(reader, "numero_prestation"),
                NumeroDemande = OutilData.GetStringFromReader(reader, "numero_demande"),
                IdDevis = OutilData.GetStringFromReader(reader, "id_devis"),
                TypeDevis = OutilData.GetStringFromReader(reader, "type_devis") ?? "FULL_WORKS",
                MontantTtc = Convert.ToDecimal(reader["montant_ttc"]),
                Devise = OutilData.GetStringFromReader(reader, "devise") ?? "TND",
                DateGeneration = reader.IsDBNull(reader.GetOrdinal("date_generation")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("date_generation")),
                DateExpiration = reader.IsDBNull(reader.GetOrdinal("date_expiration")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("date_expiration")),
                StatutDevis = OutilData.GetStringFromReader(reader, "statut_devis"),
                PdfReference = OutilData.GetStringFromReader(reader, "pdf_reference"),
                CategorieClient = OutilData.GetStringFromReader(reader, "categorie_client"),
                ClientSonede = Convert.ToInt32(reader["client_sonede"]) == 1,
                EligibleFacilite = Convert.ToInt32(reader["eligible_facilite"]) == 1,
                MontantMinimumPremierVersement = reader.IsDBNull(reader.GetOrdinal("montant_min_premier_versement")) ? 0 : Convert.ToDecimal(reader["montant_min_premier_versement"]),
                TauxInteret = reader.IsDBNull(reader.GetOrdinal("taux_interet")) ? 0 : Convert.ToDecimal(reader["taux_interet"]),
                ValidatedByOffice = reader.IsDBNull(reader.GetOrdinal("validated_by_office")) ? false : Convert.ToInt32(reader["validated_by_office"]) == 1,
                DateValidationOffice = reader.IsDBNull(reader.GetOrdinal("date_validation_office")) ? (DateTime?)null : reader.GetDateTime(reader.GetOrdinal("date_validation_office"))
            };
        }

        public Task<List<SicQuoteContextResult>> GetQuotesByBranchementAsync(
            MongoDB.Bson.ObjectId branchementId,
            CancellationToken cancellationToken = default)
        {
            return Task.FromResult(new List<SicQuoteContextResult>());
        }
    }
}
