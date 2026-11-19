using System;

namespace ObjetMetier.PaiementDevis
{
    public static class DevisExpirationHelper
    {
        public const int ExpirationDays = 90;

        public static DateTime CalculateExpirationDate(DateTime dateDevis)
        {
            return dateDevis.AddDays(ExpirationDays);
        }

        public static DateTime GetEffectiveExpirationDate(DateTime? dateExpiration, DateTime? dateDevis)
        {
            if (dateExpiration.HasValue)
            {
                return dateExpiration.Value;
            }
            if (dateDevis.HasValue)
            {
                return CalculateExpirationDate(dateDevis.Value);
            }
            return DateTime.UtcNow.AddDays(ExpirationDays);
        }

        public static bool IsExpired(DateTime? dateExpiration, DateTime? dateDevis, DateTime? nowUtc = null)
        {
            var effectiveNow = nowUtc ?? DateTime.UtcNow;
            var effectiveExpiration = GetEffectiveExpirationDate(dateExpiration, dateDevis);
            return effectiveNow > effectiveExpiration;
        }

        public static bool IsDevisExpired(Devis devis, DateTime? nowUtc = null)
        {
            if (devis == null) return true;
            return IsExpired(devis.DateExpiration, devis.DateDevis, nowUtc);
        }

        public static bool IsPayable(DateTime? dateExpiration, DateTime? dateDevis, bool validatedByOffice, DateTime? nowUtc = null)
        {
            // Payable if NOT expired OR validated by subscriber office
            bool expired = IsExpired(dateExpiration, dateDevis, nowUtc);
            return !expired || validatedByOffice;
        }

        public static bool IsDevisPayable(Devis devis, DateTime? nowUtc = null)
        {
            if (devis == null) return false;
            return IsPayable(devis.DateExpiration, devis.DateDevis, devis.ValidatedByOffice, nowUtc);
        }
    }
}
