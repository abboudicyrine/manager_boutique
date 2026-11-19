using ObjetMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.Data;
using System.Globalization;
using System.Threading;
using System.Threading.Tasks;
using Oracle.ManagedDataAccess.Client;

using IGestionMetier.PaiementDevis;

namespace GMF.GestionMetierGmf.PaiementDevis
{
    /// <summary>
    /// Read-only Oracle repository for querying GMF_CRM.V_PORT_DEVIS_BRANCHEMENT.
    /// Strictly read-only: no writes, inserts, updates, or deletes against Oracle.
    /// </summary>
    public class GestionGmfDevisBranchement : IGestionGmfDevisBranchement
    {
        private const string SelectBaseQuery =
            "SELECT ID_DEVIS, REF_DEVIS, LIB_DEVIS, MNT_DEVIS, NUM_DOS, DTE_DEVIS, NOM_DOS, USR, USERNAME, PASSWORD, URL, ALL_PATH, DROIT_FACILITE " +
            "FROM GMF_CRM.V_PORT_DEVIS_BRANCHEMENT";

        public async Task<List<SicDevisBranchementRow>> ListAllDevisDepuisGmfAsync(CancellationToken cancellationToken = default)
        {
            var list = new List<SicDevisBranchementRow>();
            using (var con = new OracleConnection(OutilData.ConnectionString))
            {
                await con.OpenAsync(cancellationToken);
                using (var cmd = con.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = SelectBaseQuery;

                    using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            list.Add(CreateFromReader(reader));
                        }
                    }
                }
            }
            return list;
        }

        public async Task<List<SicDevisBranchementRow>> ListDevisByNumDosDepuisGmfAsync(string numDos, CancellationToken cancellationToken = default)
        {
            var list = new List<SicDevisBranchementRow>();
            if (string.IsNullOrWhiteSpace(numDos)) return list;

            using (var con = new OracleConnection(OutilData.ConnectionString))
            {
                await con.OpenAsync(cancellationToken);
                using (var cmd = con.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = SelectBaseQuery + " WHERE TRIM(NUM_DOS) = :numDos";
                    cmd.Parameters.Add("numDos", numDos.Trim());

                    using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            list.Add(CreateFromReader(reader));
                        }
                    }
                }
            }
            return list;
        }

        public async Task<List<SicDevisBranchementRow>> ListDevisByUserDepuisGmfAsync(string usr, CancellationToken cancellationToken = default)
        {
            var list = new List<SicDevisBranchementRow>();
            if (string.IsNullOrWhiteSpace(usr)) return list;

            using (var con = new OracleConnection(OutilData.ConnectionString))
            {
                await con.OpenAsync(cancellationToken);
                using (var cmd = con.CreateCommand())
                {
                    cmd.BindByName = true;
                    cmd.CommandText = SelectBaseQuery + " WHERE TRIM(USR) = :usr";
                    cmd.Parameters.Add("usr", usr.Trim());

                    using (var reader = await cmd.ExecuteReaderAsync(cancellationToken))
                    {
                        while (await reader.ReadAsync(cancellationToken))
                        {
                            list.Add(CreateFromReader(reader));
                        }
                    }
                }
            }
            return list;
        }

        public List<SicDevisBranchementRow> ListAllDevisDepuisGmf()
        {
            return ListAllDevisDepuisGmfAsync(CancellationToken.None).GetAwaiter().GetResult();
        }

        public List<SicDevisBranchementRow> ListDevisByNumDosDepuisGmf(string numDos)
        {
            return ListDevisByNumDosDepuisGmfAsync(numDos, CancellationToken.None).GetAwaiter().GetResult();
        }

        public List<SicDevisBranchementRow> ListDevisByUserDepuisGmf(string usr)
        {
            return ListDevisByUserDepuisGmfAsync(usr, CancellationToken.None).GetAwaiter().GetResult();
        }

        /// <summary>
        /// Maps an Oracle data reader row into SicDevisBranchementRow.
        /// Ensures robust decimal conversion and normalized string fields.
        /// </summary>
        public static SicDevisBranchementRow CreateFromReader(IDataReader reader)
        {
            var row = new SicDevisBranchementRow();

            row.IdDevis = GetString(reader, "ID_DEVIS");
            row.RefDevis = GetString(reader, "REF_DEVIS");
            row.LibDevis = GetString(reader, "LIB_DEVIS");
            row.MntDevis = GetDecimal(reader, "MNT_DEVIS");
            row.NumDos = GetString(reader, "NUM_DOS");
            row.DteDevis = GetDateTime(reader, "DTE_DEVIS");
            row.NomDos = GetString(reader, "NOM_DOS");
            row.Usr = GetString(reader, "USR");

            // Technical credentials (read for deserialization only, never saved to Mongo)
            row.Username = GetString(reader, "USERNAME");
            row.Password = GetString(reader, "PASSWORD");
            row.Url = GetString(reader, "URL");
            row.AllPath = GetString(reader, "ALL_PATH");
            row.DroitFacilite = GetString(reader, "DROIT_FACILITE");

            return row;
        }

        private static string GetString(IDataReader reader, string col)
        {
            try
            {
                int ordinal = reader.GetOrdinal(col);
                if (reader.IsDBNull(ordinal)) return null;
                var val = reader.GetValue(ordinal);
                return val?.ToString()?.Trim();
            }
            catch (Exception)
            {
                return null;
            }
        }

        private static decimal GetDecimal(IDataReader reader, string col)
        {
            int ordinal = reader.GetOrdinal(col);
            if (reader.IsDBNull(ordinal)) return 0m;
            var val = reader.GetValue(ordinal);
            if (val is decimal d) return d;
            if (val is double dbl) return Convert.ToDecimal(dbl);
            if (val is float f) return Convert.ToDecimal(f);
            if (val is int i) return Convert.ToDecimal(i);
            if (val is long l) return Convert.ToDecimal(l);

            var str = val.ToString()?.Trim();
            if (string.IsNullOrEmpty(str)) return 0m;

            if (decimal.TryParse(str, NumberStyles.Any, CultureInfo.InvariantCulture, out var parsed))
                return parsed;
            if (decimal.TryParse(str, NumberStyles.Any, CultureInfo.GetCultureInfo("fr-FR"), out var parsedFr))
                return parsedFr;

            return Convert.ToDecimal(val, CultureInfo.InvariantCulture);
        }

        private static DateTime GetDateTime(IDataReader reader, string col)
        {
            int ordinal = reader.GetOrdinal(col);
            if (reader.IsDBNull(ordinal)) return DateTime.MinValue;
            var val = reader.GetValue(ordinal);
            if (val is DateTime dt) return dt;

            var str = val.ToString()?.Trim();
            if (string.IsNullOrEmpty(str)) return DateTime.MinValue;

            if (DateTime.TryParse(str, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsedDt))
                return parsedDt;
            if (DateTime.TryParse(str, out var parsedLocal))
                return parsedLocal;

            return DateTime.MinValue;
        }
    }
}
