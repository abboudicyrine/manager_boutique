using ObjetMetier.Branchement;
using System;
using System.Data;
using System.Text;
using ObjetMetier;
using Oracle.ManagedDataAccess.Client;

namespace GMF.GestionMetierGmf.Branchement
{
    using Branchement = ObjetMetier.Branchement.Branchement;
    public class GestionGmfBranchement
    {
        public ProprietaireSonedeInfo GetSonedeData(string referenceSonede)
        {
            if (string.IsNullOrEmpty(referenceSonede))
            {
                return new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Référence SONEDE vide ou invalide."
                };
            }

            // Build connection string with custom timeout to avoid hanging threads
            string baseConnString = OutilData.ConnectionString;
            var connBuilder = new OracleConnectionStringBuilder(baseConnString)
            {
                ConnectionTimeout = 5 // Limit connection timeout to 5 seconds
            };

            try
            {
                using (OracleConnection con = new OracleConnection(connBuilder.ConnectionString))
                {
                    using (OracleCommand cmd = con.CreateCommand())
                    {
                        con.Open();
                        cmd.BindByName = true;
                        cmd.CommandTimeout = 5; // Limit execution timeout to 5 seconds

                        StringBuilder sb = new StringBuilder();
                        sb.Append(" select son.reference_sonede, ");
                        sb.Append("        son.spt_refe_sonede, ");
                        sb.Append("        son.par_refe_sonede, ");
                        sb.Append("        son.par_lname_sonede, ");
                        sb.Append("        son.street_sonede, ");
                        sb.Append("        son.zipcode_sonede, ");
                        sb.Append("        son.code_arrondissement, ");
                        sb.Append("        son.email, ");
                        sb.Append("        son.tel ");
                        sb.Append(" from v_port_branchement_sonedeinfo son ");
                        sb.Append(" where trim(son.reference_sonede) = :reference ");

                        cmd.CommandText = sb.ToString();
                        cmd.Parameters.Add("reference", referenceSonede.Trim());

                        using (OracleDataReader reader = cmd.ExecuteReader())
                        {
                            if (reader.Read())
                            {
                                return MapFromReader(reader);
                            }
                        }
                    }
                }

                // If connection succeeded but no record was found
                return new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Référence SONEDE introuvable."
                };
            }
            catch (OracleException oex)
            {
                // Never throw Oracle exceptions to Angular. Return standard "SIC unavailable" message.
                System.Diagnostics.Trace.WriteLine($"[GMF Oracle Error] Code: {oex.Number}, Message: {oex.Message}");
                
                return new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Service SIC momentanément indisponible."
                };
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"[GMF System Error] Message: {ex.Message}");
                
                return new ProprietaireSonedeInfo
                {
                    Success = false,
                    Message = "Service SIC momentanément indisponible."
                };
            }
        }

        private ProprietaireSonedeInfo MapFromReader(OracleDataReader reader)
        {
            var response = new ProprietaireSonedeInfo
            {
                Success = true,
                Message = "Référence trouvée.",
                ReferenceSonede = OutilData.GetStringFromReader(reader, "reference_sonede"),
                ContratSonede = OutilData.GetStringFromReader(reader, "reference_sonede"),
                ReferencePrestation = OutilData.GetStringFromReader(reader, "spt_refe_sonede"),
                ReferencePartenaire = OutilData.GetStringFromReader(reader, "par_refe_sonede"),
                NomProprietaire = OutilData.GetStringFromReader(reader, "par_lname_sonede"),
                Proprietaire = OutilData.GetStringFromReader(reader, "par_lname_sonede"),
                Adresse = OutilData.GetStringFromReader(reader, "street_sonede"),
                CodePostal = OutilData.GetStringFromReader(reader, "zipcode_sonede"),
                CodeArrondissement = OutilData.GetStringFromReader(reader, "code_arrondissement"),
                Email = OutilData.GetStringFromReader(reader, "email"),
                Telephone = OutilData.GetStringFromReader(reader, "tel"),
                
                // Initialize default values for the rest of properties
                Nom = string.Empty,
                Prenom = string.Empty,
                TypePieceIdentite = string.Empty,
                NumPieceIdentite = string.Empty,
                LibelleArrondissement = string.Empty,
                CodeGouvernorat = string.Empty,
                LibelleGouvernorat = string.Empty,
                StatutContrat = string.Empty,
                TypeClient = string.Empty,
                DateDerniereMaj = null
            };

            response.Nom = response.NomProprietaire ?? string.Empty;
            response.Prenom = string.Empty;

            return response;
        }
    }
}
