using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using ObjetMetier.PaiementDevis;

namespace GestionMetier.PaiementDevis
{
    public static class WebPaymentPdfGenerator
    {
        public static byte[] GenerateSlip(PaymentTransaction tx, string citizenName = null)
        {
            var sb = new StringBuilder();

            // PDF content stream commands
            var content = new StringBuilder();
            
            // Header box
            content.AppendLine("0.1 0.3 0.6 rg"); // ONAS blue banner
            content.AppendLine("40 760 515 50 re f");
            content.AppendLine("1 1 1 rg"); // White text
            content.AppendLine("BT /F1 14 Tf 55 788 Td (OFFICE NATIONAL DE L'ASSAINISSEMENT - ONAS) Tj ET");
            content.AppendLine("BT /F2 10 Tf 55 770 Td (REPUBLIQUE TUNISIENNE - PORTAIL DES SERVICES EN LIGNE) Tj ET");

            // Document Title
            content.AppendLine("0 0 0 rg");
            content.AppendLine("BT /F1 15 Tf 50 725 Td (RECU RECAPITULATIF DE PAIEMENT EN LIGNE) Tj ET");
            content.AppendLine("BT /F2 10 Tf 50 710 Td (Rattachement prestation SIC et justification administrative) Tj ET");
            content.AppendLine("0.7 0.7 0.7 RG 1 w 50 698 m 545 698 l S"); // Divider

            // Details section
            int y = 670;
            void DrawField(string label, string value)
            {
                var safeLabel = EscapePdf(label ?? "");
                var safeVal = EscapePdf(value ?? "-");
                content.AppendLine($"0.2 0.2 0.2 rg BT /F1 10 Tf 55 {y} Td ({safeLabel} :) Tj ET");
                content.AppendLine($"0 0 0 rg BT /F2 10 Tf 220 {y} Td ({safeVal}) Tj ET");
                y -= 22;
            }

            DrawField("Dossier de Branchement", tx.NumeroDemande);
            DrawField("Identifiant Prestation SIC", tx.SicPrestationNumber);
            DrawField("Reference Devis", tx.QuoteId);
            DrawField("Type de Prestation", tx.QuoteType.ToString() == "FullWorks" ? "Devis Travaux Complets" : "Devis Surveillance Technique");
            DrawField("Compte Citoyen", tx.UserLogin);
            if (!string.IsNullOrWhiteSpace(citizenName))
            {
                DrawField("Nom du Demandeur", citizenName);
            }
            DrawField("Montant Paye", $"{tx.QuoteAmount:F3} {tx.Currency ?? "TND"}");
            DrawField("Mode de Paiement", "Comptant en Ligne (ClickToPay)");
            DrawField("Date du Paiement", tx.PaymentDate?.ToString("dd/MM/yyyy HH:mm:ss") ?? tx.CreatedAtUtc.ToString("dd/MM/yyyy HH:mm:ss") + " UTC");
            DrawField("Reference Transaction", tx.ExternalTransactionId);
            DrawField("Code d'Autorisation", tx.AuthorizationCode ?? "N/A");
            DrawField("Carte Bancaire", tx.CardMask ?? "XXXX-XXXX-XXXX-XXXX");
            DrawField("Statut Financier", tx.Status.ToString());
            if (tx.IsProcessedByAdmin)
            {
                DrawField("Traitement Administratif", $"Traite par {tx.ProcessedByAdminLogin} le {tx.ProcessedAtUtc:dd/MM/yyyy HH:mm}");
            }
            else
            {
                DrawField("Traitement Administratif", "A traiter dans le SIC");
            }

            // Notice Box
            y -= 15;
            content.AppendLine("0.95 0.95 0.95 rg 45 " + (y - 45) + " 505 55 re f");
            content.AppendLine("0.8 0.8 0.8 RG 1 w 45 " + (y - 45) + " 505 55 re S");
            content.AppendLine("0.3 0.3 0.3 rg");
            content.AppendLine($"BT /F1 9 Tf 55 {y - 12} Td (AVIS IMPORTANT POUR L'AGENT ONAS :) Tj ET");
            content.AppendLine($"BT /F2 8 Tf 55 {y - 26} Td (Ce document atteste de la reussite de la transaction electronique via ClickToPay.) Tj ET");
            content.AppendLine($"BT /F2 8 Tf 55 {y - 38} Td (Veuillez reporter le code d'autorisation dans la prestation SIC puis marquer la transaction comme traitee.) Tj ET");

            // Footer
            content.AppendLine("0.5 0.5 0.5 rg");
            content.AppendLine("0.8 0.8 0.8 RG 0.5 w 50 50 m 545 50 l S");
            content.AppendLine("BT /F2 8 Tf 50 38 Td (Office National de l'Assainissement - Document genere automatiquement par le portail d'administration) Tj ET");
            content.AppendLine($"BT /F2 8 Tf 430 38 Td (Edition : {DateTime.UtcNow:dd/MM/yyyy HH:mm} UTC) Tj ET");

            byte[] contentBytes = Encoding.ASCII.GetBytes(content.ToString());

            // Build PDF file structure
            using var ms = new MemoryStream();
            using var writer = new StreamWriter(ms, Encoding.ASCII, 1024, leaveOpen: true);

            var offsets = new List<long>();

            void WriteLine(string line)
            {
                writer.Write(line + "\n");
            }

            WriteLine("%PDF-1.4");

            // Obj 1: Catalog
            writer.Flush();
            offsets.Add(ms.Position);
            WriteLine("1 0 obj\n<< /Type /Catalog /Pages 2 0 R >>\nendobj");

            // Obj 2: Pages
            writer.Flush();
            offsets.Add(ms.Position);
            WriteLine("2 0 obj\n<< /Type /Pages /Kids [ 3 0 R ] /Count 1 >>\nendobj");

            // Obj 3: Page
            writer.Flush();
            offsets.Add(ms.Position);
            WriteLine("3 0 obj\n<< /Type /Page /Parent 2 0 R /MediaBox [ 0 0 595 842 ] /Resources << /Font << /F1 5 0 R /F2 6 0 R >> >> /Contents 4 0 R >>\nendobj");

            // Obj 4: Contents
            writer.Flush();
            offsets.Add(ms.Position);
            WriteLine($"4 0 obj\n<< /Length {contentBytes.Length} >>\nstream");
            writer.Flush();
            ms.Write(contentBytes, 0, contentBytes.Length);
            WriteLine("\nendstream\nendobj");

            // Obj 5: Font Helvetica-Bold
            writer.Flush();
            offsets.Add(ms.Position);
            WriteLine("5 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica-Bold >>\nendobj");

            // Obj 6: Font Helvetica
            writer.Flush();
            offsets.Add(ms.Position);
            WriteLine("6 0 obj\n<< /Type /Font /Subtype /Type1 /BaseFont /Helvetica >>\nendobj");

            // xref
            writer.Flush();
            long xrefOffset = ms.Position;
            WriteLine("xref");
            WriteLine($"0 {offsets.Count + 1}");
            WriteLine("0000000000 65535 f ");
            foreach (var off in offsets)
            {
                WriteLine($"{off:D10} 00000 n ");
            }

            WriteLine("trailer");
            WriteLine($"<< /Size {offsets.Count + 1} /Root 1 0 R >>");
            WriteLine("startxref");
            WriteLine(xrefOffset.ToString());
            WriteLine("%%EOF");
            writer.Flush();

            return ms.ToArray();
        }

        private static string EscapePdf(string text)
        {
            if (string.IsNullOrEmpty(text)) return "";
            // Replace non-ASCII characters to keep clean standard PDF Helvetica compatibility
            var normalized = text.Normalize(NormalizationForm.FormD);
            var sb = new StringBuilder();
            foreach (char c in normalized)
            {
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(c) != System.Globalization.UnicodeCategory.NonSpacingMark)
                {
                    if (c == '(') sb.Append("\\(");
                    else if (c == ')') sb.Append("\\)");
                    else if (c == '\\') sb.Append("\\\\");
                    else if (c >= 32 && c <= 126) sb.Append(c);
                    else sb.Append(' ');
                }
            }
            return sb.ToString();
        }
    }
}
