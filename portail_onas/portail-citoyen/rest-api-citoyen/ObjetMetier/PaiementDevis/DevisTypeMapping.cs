using System;

namespace ObjetMetier.PaiementDevis
{
    public static class DevisTypeMapping
    {
        public const string FullWorks = "FULL_WORKS";
        public const string TechnicalSupport = "TECHNICAL_SUPPORT";
        public const string Unknown = "UNKNOWN";

        public const string OracleLibDevisTravaux = "DEVIS TRAVAUX";
        public const string OracleLibDevisSurveillance = "DEVIS SURVEILLANCE";

        /// <summary>
        /// Maps Oracle LIB_DEVIS to portal normalized TypeDevis.
        /// DEVIS TRAVAUX -> FULL_WORKS
        /// DEVIS SURVEILLANCE -> TECHNICAL_SUPPORT
        /// Any unrecognized label returns UNKNOWN (does NOT silently map to FULL_WORKS).
        /// </summary>
        public static string MapOracleLibToTypeDevis(string libDevis)
        {
            if (string.IsNullOrWhiteSpace(libDevis))
            {
                return Unknown;
            }

            var normalized = libDevis.Trim().ToUpperInvariant();

            if (normalized == OracleLibDevisTravaux || normalized.Contains("TRAVAUX"))
            {
                return FullWorks;
            }

            if (normalized == OracleLibDevisSurveillance || normalized.Contains("SURVEILLANCE") || normalized.Contains("ACCOMPAGNEMENT"))
            {
                return TechnicalSupport;
            }

            return Unknown;
        }
    }
}
