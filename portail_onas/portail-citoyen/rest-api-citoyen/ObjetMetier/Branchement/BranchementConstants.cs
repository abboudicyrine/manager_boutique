namespace ObjetMetier.Branchement
{
    public static class BranchementEtats
    {
        public const string Brouillon = "0";
        public const string AttentePiecesInitiales = "1";
        public const string EnCoursTraitement = "2";
        public const string Validee = "3";
        public const string Rejetee = "4";
        public const string AttenteComplement = "5";
        public const string PaiementConfirme = "10";
    }

    public static class BranchementPaymentStatuses
    {
        public const string NonRequis = "NOT_REQUIRED";
        public const string EnAttenteDevis = "WAITING_FOR_QUOTE";
        public const string DevisDisponible = "QUOTE_READY";
        public const string Initie = "INITIATED";
        public const string EnCours = "PROCESSING";
        public const string Paye = "PAID";
        public const string Echoue = "FAILED";
        public const string Annule = "CANCELLED";
        public const string Expire = "EXPIRED";
    }

    public static class VoirieStatuses
    {
        public const string NonRequise = "NON_REQUISE";
        public const string Requise = "REQUISE";
        public const string Soumise = "SOUMISE";
        public const string Validee = "VALIDEE";
        public const string Refusee = "REFUSEE";
    }

    public static class BranchementDocumentStatuses
    {
        public const string InitialDocumentsPending = "INITIAL_DOCUMENTS_PENDING";
        public const string InitialDocumentsComplete = "INITIAL_DOCUMENTS_COMPLETE";
        public const string ComplementRequested = "COMPLEMENT_REQUESTED";
        public const string ComplementSubmitted = "COMPLEMENT_SUBMITTED";
        public const string AfterSurveyDocumentsPending = "AFTER_SURVEY_DOCUMENTS_PENDING";
        public const string AfterSurveyDocumentsComplete = "AFTER_SURVEY_COMPLETE";
        public const string AfterPaymentDocumentsPending = "AFTER_PAYMENT_PENDING";
        public const string Complete = "COMPLETE";
        public const string NotApplicable = "NOT_APPLICABLE";
        public const string DocumentsComplete = "DOCUMENTS_COMPLETE";

        public static string Calculate(Branchement model)
        {
            if (model == null) return InitialDocumentsPending;

            bool hasActiveComplement = IsComplementActive(model);
            bool isAfterPaymentActive = model.StatutPaiement == "PAID" || model.Etat == "10";

            return Calculate(model.Etat, model.ListDocument, hasActiveComplement, model.StatutVoirie, isAfterPaymentActive, false);
        }

        public static bool IsComplementActive(Branchement model)
        {
            if (model == null) return false;
            if (model.Etat == "5") return true;
            if (model.Historique == null || model.Historique.Count == 0) return false;

            for (int i = model.Historique.Count - 1; i >= 0; i--)
            {
                var entry = model.Historique[i];
                if (entry.Action == BranchementWorkflowAction.Complement)
                {
                    return true;
                }
                if (entry.Action == BranchementWorkflowAction.ComplementSubmitted)
                {
                    return false;
                }
            }

            return false;
        }

        public static string Calculate(string etat, System.Collections.Generic.List<BranchementDocument> listDocument)
        {
            return Calculate(etat, listDocument, etat == "5", null, false, false);
        }

        public static string Calculate(
            string etat,
            System.Collections.Generic.List<BranchementDocument> listDocument,
            bool hasActiveComplementRequest,
            bool isAfterSurveyStageActive,
            bool isAfterPaymentStageActive)
        {
            return Calculate(etat, listDocument, hasActiveComplementRequest, null, isAfterPaymentStageActive, isAfterSurveyStageActive);
        }

        public static string Calculate(
            string etat,
            System.Collections.Generic.List<BranchementDocument> listDocument,
            bool hasActiveComplementRequest,
            string statutVoirie,
            bool isAfterPaymentStageActive,
            bool isNonVoirieAfterSurveyActive = false)
        {
            if (listDocument == null) return InitialDocumentsPending;

            // 1. Check INITIAL stage documents
            bool missingInitial = false;
            foreach (var d in listDocument)
            {
                bool isInitial = string.IsNullOrWhiteSpace(d.Stage) || string.Equals(d.Stage, "INITIAL", System.StringComparison.OrdinalIgnoreCase);
                if (isInitial && d.IsRequired && (!d.IsUploaded || string.IsNullOrWhiteSpace(d.FilePath)))
                {
                    missingInitial = true;
                    break;
                }
            }

            if (missingInitial)
            {
                return InitialDocumentsPending;
            }

            // 2. Check COMPLEMENT stage documents if active
            if (hasActiveComplementRequest)
            {
                bool missingComplement = false;
                bool hasComplement = false;
                foreach (var d in listDocument)
                {
                    bool isComplement = string.Equals(d.Stage, "COMPLEMENT", System.StringComparison.OrdinalIgnoreCase);
                    if (isComplement)
                    {
                        hasComplement = true;
                        if (d.IsRequired && (!d.IsUploaded || string.IsNullOrWhiteSpace(d.FilePath)))
                        {
                            missingComplement = true;
                            break;
                        }
                    }
                }

                if (hasComplement)
                {
                    if (missingComplement)
                    {
                        return ComplementRequested;
                    }
                    return ComplementSubmitted;
                }
            }

            // 3. Check AFTER_SURVEY stage documents
            // StatutVoirie is AUTHORITATIVE for DEMANDE_VOIRIE:
            // - StatutVoirie == null or NON_REQUISE => Voirie is NOT requested. DEMANDE_VOIRIE is not missing.
            // - StatutVoirie == SOUMISE or VALIDEE => Document is already submitted or validated. Not missing.
            // - StatutVoirie == REQUISE or REFUSEE => Admin explicitly requested/rejected voirie. Missing until uploaded.
            bool isVoirieRequired = string.Equals(statutVoirie, VoirieStatuses.Requise, System.StringComparison.OrdinalIgnoreCase)
                || string.Equals(statutVoirie, VoirieStatuses.Refusee, System.StringComparison.OrdinalIgnoreCase);

            bool missingAfterSurvey = false;
            bool hasAfterSurvey = false;
            foreach (var d in listDocument)
            {
                bool isAfterSurvey = string.Equals(d.Stage, "AFTER_SURVEY", System.StringComparison.OrdinalIgnoreCase);
                if (isAfterSurvey)
                {
                    bool isVoirieDoc = string.Equals(d.Code, "DEMANDE_VOIRIE", System.StringComparison.OrdinalIgnoreCase);
                    if (isVoirieDoc)
                    {
                        if (isVoirieRequired)
                        {
                            hasAfterSurvey = true;
                            if (!d.IsUploaded || string.IsNullOrWhiteSpace(d.FilePath))
                            {
                                missingAfterSurvey = true;
                                break;
                            }
                        }
                    }
                    else if (isNonVoirieAfterSurveyActive)
                    {
                        hasAfterSurvey = true;
                        if (d.IsRequired && (!d.IsUploaded || string.IsNullOrWhiteSpace(d.FilePath)))
                        {
                            missingAfterSurvey = true;
                            break;
                        }
                    }
                }
            }

            // Also: if Voirie is explicitly required but DEMANDE_VOIRIE is not in listDocument at all:
            if (isVoirieRequired && !missingAfterSurvey)
            {
                var vDoc = listDocument.Find(d => string.Equals(d.Code, "DEMANDE_VOIRIE", System.StringComparison.OrdinalIgnoreCase));
                if (vDoc == null || !vDoc.IsUploaded || string.IsNullOrWhiteSpace(vDoc.FilePath))
                {
                    hasAfterSurvey = true;
                    missingAfterSurvey = true;
                }
            }

            if (hasAfterSurvey && missingAfterSurvey)
            {
                return AfterSurveyDocumentsPending;
            }

            // 4. Check AFTER_PAYMENT stage documents if active
            if (isAfterPaymentStageActive)
            {
                bool missingAfterPayment = false;
                bool hasAfterPayment = false;
                foreach (var d in listDocument)
                {
                    bool isAfterPayment = string.Equals(d.Stage, "AFTER_PAYMENT", System.StringComparison.OrdinalIgnoreCase);
                    if (isAfterPayment)
                    {
                        hasAfterPayment = true;
                        if (d.IsRequired && (!d.IsUploaded || string.IsNullOrWhiteSpace(d.FilePath)))
                        {
                            missingAfterPayment = true;
                            break;
                        }
                    }
                }

                if (hasAfterPayment && missingAfterPayment)
                {
                    return AfterPaymentDocumentsPending;
                }
            }

            return DocumentsComplete;
        }
    }
}
