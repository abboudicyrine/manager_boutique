using AdminWebApi.Contracts.Responses;
using GestionMetier.Exceptions;

namespace AdminWebApi.Mappers
{
    public static class ApiBusinessMessageMapper
    {
        public static ApiBusinessErrorResponse From(BusinessException exception)
        {
            if (exception == null)
            {
                return new ApiBusinessErrorResponse
                {
                    Code = "UNEXPECTED_ERROR",
                    Message = "Une erreur inattendue est survenue.",
                    MessageFr = "Une erreur inattendue est survenue.",
                    MessageAr = "حدث خطأ غير متوقع."
                };
            }

            return exception.Code switch
            {
                "SIC_PRESTATION_MISMATCH" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "La prestation SIC saisie ne correspond pas à cette demande ou na pas pu être confirmée. Vérifiez le numéro et larrondissement.",
                        MessageAr = "رقم خدمة SIC المدخل لا يتطابق مع هذا الطلب أو تعذر التحقق منه. يرجى مراجعة الرقم والدائرة المعنية.",
                        Message = "La prestation SIC saisie ne correspond pas à cette demande ou na pas pu être confirmée. Vérifiez le numéro et larrondissement."
                    },

                "SAME_SIC_PRESTATION" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "Le nouveau numéro de prestation SIC est identique au numéro actuel.",
                        MessageAr = "رقم خدمة SIC الجديد مطابق للرقم الحالي.",
                        Message = "Le nouveau numéro de prestation SIC est identique au numéro actuel."
                    },

                "INVALID_WORKFLOW_STATE" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "La demande n'est pas dans un état autorisant la modification.",
                        MessageAr = "الطلب ليس في حالة تسمح بالتعديل.",
                        Message = "La demande n'est pas dans un état autorisant la modification."
                    },

                "INVALID_ARRONDISSEMENT_FORMAT" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "Le code arrondissement de la demande est invalide (doit être numérique de 4 à 10 chiffres).",
                        MessageAr = "رمز الدائرة للطلب غير صالح (يجب أن يتكون من 4 إلى 10 أرقام).",
                        Message = "Le code arrondissement de la demande est invalide."
                    },

                "INVALID_MOTIF" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "Le motif de modification est obligatoire et doit contenir au moins 5 caractères.",
                        MessageAr = "سبب التعديل إجباري ويجب أن يحتوي على 5 أحرف على الأقل.",
                        Message = "Le motif de modification est obligatoire et doit contenir au moins 5 caractères."
                    },

                "PAID_PRESTATION_CANNOT_BE_MODIFIED" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "Le numéro de prestation SIC ne peut plus être modifié car un paiement a déjà été enregistré pour cette demande.",
                        MessageAr = "لا يمكن تعديل رقم خدمة SIC لأن عملية الدفع قد تم تسجيلها بالفعل لهذا الطلب.",
                        Message = "Le numéro de prestation SIC ne peut plus être modifié car un paiement a déjà été enregistré pour cette demande."
                    },

                "INVALID_WORKFLOW_TRANSITION" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "Transition de statut invalide. La demande doit être en cours d'instruction.",
                        MessageAr = "انتقال حالة غير صالح. يجب أن يكون الطلب قيد الدراسة.",
                        Message = "Transition de statut invalide. La demande doit être en cours d'instruction."
                    },

                "INVALID_SIC_PRESTATION" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "Veuillez saisir un numéro de prestation SIC valide.",
                        MessageAr = "يرجى إدخال رقم خدمة SIC صالح.",
                        Message = "Veuillez saisir un numéro de prestation SIC valide."
                    },

                "MISSING_ARRONDISSEMENT" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "Le code arrondissement de la demande est manquant.",
                        MessageAr = "رمز الدائرة للطلب مفقود.",
                        Message = "Le code arrondissement de la demande est manquant."
                    },

                "BRANCHEMENT_ALREADY_VALIDATED" =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        MessageFr = "La demande a déjà été validée.",
                        MessageAr = "الطلب مقبول بالفعل.",
                        Message = "La demande a déjà été validée."
                    },

                _ =>
                    new ApiBusinessErrorResponse
                    {
                        Code = exception.Code,
                        Message = "Une erreur métier est survenue.",
                        MessageFr = "Une erreur métier est survenue.",
                        MessageAr = "حدث خطأ وظيفي."
                    }
            };
        }
    }
}
