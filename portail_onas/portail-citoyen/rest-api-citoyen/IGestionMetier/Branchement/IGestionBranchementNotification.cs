using ObjetMetier.Branchement;
using ObjetMetier.Notifications;
using ObjetMetier;
using System.Collections.Generic;
using System.Threading.Tasks;
using System;

namespace IGestionMetier.Branchement
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public interface IGestionBranchementNotification
    {
        /// <summary>
        /// Sends an email notification to the citizen based on the status change of a Branchement request.
        /// </summary>
        /// <param name="branchement">The Branchement request object</param>
        /// <param name="targetEtat">The target state (e.g. SOUMISE, EN_COURS_TRAITEMENT, COMPLEMENT_DEMANDE, VALIDEE, REJETEE)</param>
        /// <param name="lang">The preferred language of the notification (default is "fr")</param>
        /// <returns>True if the notification was sent successfully; otherwise false.</returns>
        bool SendStatusNotification(Branchement branchement, string targetEtat, string lang = "fr");

        // V2.0 Portal Notifications
        Task<Notification> CreatePortalNotificationAsync(Branchement branchement, string targetEtat, string lang = "fr", bool emailSent = false);

        /// <summary>
        /// Sends a templated quote payment confirmation email to the citizen after successful payment.
        /// Updates the provided existing portal notification with EmailSent = true upon success.
        /// </summary>
        Task<bool> SendPaymentConfirmationEmailAsync(
            Branchement demand,
            ObjetMetier.PaiementDevis.PaymentTransaction transaction,
            Notification portalNotification,
            string lang = null);
    }
}

