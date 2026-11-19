using System;
using System.Collections.Generic;
using ObjetMetier;

namespace GestionMetier
{
    public static class CodeArrondissementConfiguration
    {
        private static DateTime _now = DateTime.UtcNow;

        private static CodeArrondissement Create(
            string codePostal,
            string codeArrondissement,
            string libelleFr,
            string libelleAr,
            string gouvernorat,
            string delegation,
            bool isDefault = false)
        {
            return new CodeArrondissement
            {
                CodePostal = codePostal,
                CodeArrondissementValue = codeArrondissement,
                LibelleArrondissementFr = libelleFr,
                LibelleArrondissementAr = libelleAr,
                Gouvernorat = gouvernorat,
                Delegation = delegation,
                IsActive = true,
                IsDefault = isDefault,
                Source = "TEST",
                DateCreation = _now,
                DateModification = _now
            };
        }

        public static List<CodeArrondissement> GetSeeds()
        {
            // Reset _now on each seed call to ensure freshness
            _now = DateTime.UtcNow;

            return new List<CodeArrondissement>
            {
                Create("1000", "211503", "Tunis Centre", "تونس الوسطى", "Tunis", "Tunis Centre"),
                Create("1001", "211504", "Tunis République", "تونس الجمهورية", "Tunis", "Tunis République"),
                Create("1002", "211500", "Tunis Belvédère", "تونس البلفيدير", "Tunis", "Tunis"),
                Create("1013", "211505", "El Menzah", "المنزه", "Tunis", "El Menzah"),
                Create("1020", "211502", "Tunis Ouest", "تونس الغربية", "Tunis", "Tunis Ouest"),
                Create("1073", "211506", "Montplaisir", "مونبليزير", "Tunis", "Montplaisir"),
                Create("2000", "211507", "Bardo", "باردو", "Tunis", "Bardo"),
                Create("2010", "211508", "Manouba", "منوبة", "Manouba", "Manouba"),
                Create("2037", "211509", "El Menzah 5", "المنزه 5", "Ariana", "El Menzah 5"),
                Create("2045", "211510", "Cité El Khadra", "حي الخضراء", "Tunis", "Cité El Khadra"),
                Create("2050", "211511", "Hammam Lif", "حمام الأنف", "Ben Arous", "Hammam Lif"),
                Create("2073", "211501", "Ariana", "أريانة", "Ariana", "Ariana"),
                Create("2080", "211512", "Ariana", "أريانة", "Ariana", "Ariana"),
                Create("2083", "211513", "Cité El Ghazala", "حي الغزالة", "Ariana", "Cité El Ghazala"),
                Create("2091", "211514", "Menzah 6", "المنزه 6", "Ariana", "El Menzah 6"),
                Create("2094", "211515", "Mnihla", "المنيهلة", "Ariana", "Mnihla"),
                Create("2097", "211516", "Boumhel", "بومهل", "Ben Arous", "Boumhel"),
                Create("3000", "211517", "Sfax", "صفاقس", "Sfax", "Sfax"),
                Create("4000", "211518", "Sousse", "سوسة", "Sousse", "Sousse"),
                Create("5000", "211519", "Monastir", "المنستير", "Monastir", "Monastir"),
                Create("6000", "211520", "Gabès", "قابس", "Gabès", "Gabès"),
                Create("7000", "211521", "Bizerte", "بنزرت", "Bizerte", "Bizerte"),
                Create("8000", "211522", "Nabeul", "نابل", "Nabeul", "Nabeul"),
                Create("9000", "211523", "Béja", "باجة", "Béja", "Béja"),
                Create("*", "219999", "Arrondissement par défaut", "الدائرة الافتراضية", "Non déterminé", "Non déterminée", true)
            };
        }
    }
}
