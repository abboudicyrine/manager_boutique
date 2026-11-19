using System;
using System.Collections.Generic;
using System.Text;
using System.Data;
using System.Reflection;
using System.Data.Common;
using Microsoft.Extensions.Configuration;


namespace GMF.GestionMetierGmf
{
    public class OutilData
    {
        public const int decimalSize = 22;

        public static string ConnectionString
        {
            get
            {
                IConfiguration _configuration = new ConfigurationBuilder()
                            .SetBasePath(Environment.CurrentDirectory)
                            .AddJsonFile("appsettings.json")
                            .Build();
                return _configuration["OracleConnection:ConnectionString"];
            }
        }

        public static bool GetBoolFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return false;
            else
                return reader.GetBoolean(numcol);
        }

        public static string GetStringFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return null;
            else
                return reader.GetString(numcol);
        }

        public static int? GetIntNullableFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return null;
            else
                return reader.GetInt32(numcol);
        }

        public static int GetIntFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return -1;
            else
                return reader.GetInt32(numcol);
        }

        public static long GetLongFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return -1;
            else
                return reader.GetInt64(numcol);
        }

        public static byte[] GetBlobFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return null;
            else
                return (byte[])reader.GetValue(numcol);
        }

        public static DateTime GetDateTimeFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return DateTime.MinValue;
            else
                return reader.GetDateTime(numcol);
        }
        public static DateTime? GetDateTimeNullableFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);

            if (reader.IsDBNull(numcol))
                return null;

            if (reader.GetDateTime(numcol) == DateTime.MinValue)
                return null;

            return reader.GetDateTime(numcol);
        }

        public static double GetDoubleFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return -1;
            else
                return reader.GetDouble(numcol);
        }

        public static double? GetDoubleNullableFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return null;
            else
                return reader.GetDouble(numcol);
        }

        public static float GetFloatFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return -1;
            else
                return reader.GetFloat(numcol);
        }

        public static object GetValueFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return null;
            else
                return reader.GetValue(numcol);
        }

        public static TimeSpan GetTimeSpanFromReader(IDataReader reader, string col)
        {
            int numcol = reader.GetOrdinal(col);
            if (reader.IsDBNull(numcol))
                return new TimeSpan(0, 0, 0, 0);
            else
                return (TimeSpan)reader.GetValue(numcol);
        }


    }
}
