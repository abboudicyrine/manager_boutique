namespace ObjetMetier
{
    public static class MailSubjectResolver
    {
        /// <summary>
        /// Resolves localized subject lines for all portal email types.
        /// </summary>
        /// <param name="emailType">The key representing the email type (e.g. RESET_PASSWORD, ACCOUNT_VALIDATION, RECLAMATION, BRANCHEMENT)</param>
        /// <param name="lang">The language code ("fr" or "ar")</param>
        /// <param name="extraInfo">Optional reference number or identifier to inject (e.g. NumeroDemande)</param>
        /// <returns>The localized subject string.</returns>
        public static string GetSubject(string emailType, string lang, string extraInfo = null)
        {
            // Normalize language, fallback to French
            if (string.IsNullOrEmpty(lang))
            {
                lang = "fr";
            }
            lang = lang.Trim().ToLower();
            if (lang != "ar" && lang != "fr")
            {
                lang = "fr";
            }

            switch (emailType.ToUpperInvariant())
            {
                case "RESET_PASSWORD":
                case "RESET-PASSWORD":
                    return lang == "ar"
                        ? "إعادة تعيين كلمة المرور - بوابة المواطن للديوان الوطني للتطهير"
                        : "Réinitialisation du mot de passe - Portail ONAS";

                case "ACCOUNT_VALIDATION":
                case "ACCOUNT-VALIDATION":
                    return lang == "ar"
                        ? "تفعيل الحساب - بوابة المواطن للديوان الوطني للتطهير"
                        : "Validation du compte - Portail ONAS";

                case "RECLAMATION":
                case "RECLAMATION-SUCCESS":
                    return lang == "ar"
                        ? "تأكيد استلام الشكوى - بوابة المواطن للديوان الوطني للتطهير"
                        : "Accusé de réception de votre réclamation - Portail ONAS";

                case "BRANCHEMENT":
                case "BRANCHEMENT-SOUMISE":
                    if (!string.IsNullOrEmpty(extraInfo))
                    {
                        return lang == "ar"
                            ? $"تأكيد استلام طلب الربط رقم {extraInfo} - بوابة المواطن للديوان الوطني للتطهير"
                            : $"Accusé de réception de votre demande de branchement N° {extraInfo} - Portail ONAS";
                    }
                    return lang == "ar"
                        ? "تأكيد استلام طلب الربط - بوابة المواطن للديوان الوطني للتطهير"
                        : "Accusé de réception de votre demande de branchement - Portail ONAS";

                case "BRANCHEMENT-VALIDEE":
                case "VALIDEE":
                    return lang == "ar"
                        ? "تم قبول طلب الربط الخاص بكم"
                        : "Votre demande de branchement a été validée";

                case "BRANCHEMENT-COMPLEMENT_DEMANDE":
                case "COMPLEMENT_DEMANDE":
                    return lang == "ar"
                        ? "مستندات إضافية مطلوبة"
                        : "Documents complémentaires demandés";

                case "BRANCHEMENT-REJETEE":
                case "REJETEE":
                    return lang == "ar"
                        ? "طلب الربط الخاص بكم"
                        : "Votre demande de branchement";

                case "PAYMENT_CONFIRMATION":
                case "PAYMENT-CONFIRMATION":
                case "CONFIRMATION_PAIEMENT":
                    if (!string.IsNullOrEmpty(extraInfo))
                    {
                        return lang == "ar"
                            ? $"تأكيد خلاص تقدير المصاريف الخاص بطلبكم {extraInfo} - بوابة الديوان الوطني للتطهير"
                            : $"Confirmation de paiement de votre devis - {extraInfo}";
                    }
                    return lang == "ar"
                        ? "تأكيد خلاص تقدير المصاريف - بوابة الديوان الوطني للتطهير"
                        : "Confirmation de paiement de votre devis - Portail ONAS";

                default:
                    return string.Empty;
            }
        }
    }
}
