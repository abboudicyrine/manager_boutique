using System.Collections.Generic;
using ObjetMetier.Branchement;
using Xunit;

namespace PortailWebApi.Tests
{
    public class BranchementStatutVoirieAuthoritativeTests
    {
        private List<BranchementDocument> CreateSampleDocuments(bool includeVoirie = true, bool voirieUploaded = false)
        {
            var list = new List<BranchementDocument>
            {
                new BranchementDocument
                {
                    Code = "CIN",
                    Stage = "INITIAL",
                    IsRequired = true,
                    IsUploaded = true,
                    FilePath = "/uploads/cin.pdf"
                },
                new BranchementDocument
                {
                    Code = "TITRE_PROPRIETE",
                    Stage = "INITIAL",
                    IsRequired = true,
                    IsUploaded = true,
                    FilePath = "/uploads/titre.pdf"
                }
            };

            if (includeVoirie)
            {
                list.Add(new BranchementDocument
                {
                    Code = "DEMANDE_VOIRIE",
                    Stage = "AFTER_SURVEY",
                    IsRequired = true,
                    IsUploaded = voirieUploaded,
                    FilePath = voirieUploaded ? "/uploads/voirie.pdf" : null
                });
            }

            return list;
        }

        [Fact]
        public void ScenarioA_StatutVoirieNull_DemandPaid_ShouldBeComplete_NotAfterSurveyPending()
        {
            // Case BR-202608-0001: Paid demand with StatutVoirie = null
            var demand = new ObjetMetier.Branchement.Branchement
            {
                NumeroDemande = "BR-202608-0001",
                Etat = "10",
                StatutPaiement = "PAID",
                StatutVoirie = null,
                ListDocument = CreateSampleDocuments(includeVoirie: true, voirieUploaded: false)
            };

            var calculated = BranchementDocumentStatuses.Calculate(demand);

            // StatutVoirie is null => DEMANDE_VOIRIE is NOT required/missing
            Assert.Equal(BranchementDocumentStatuses.DocumentsComplete, calculated);
        }

        [Fact]
        public void ScenarioB_StatutVoirieNonRequise_DemandPaid_ShouldBeComplete()
        {
            var demand = new ObjetMetier.Branchement.Branchement
            {
                NumeroDemande = "BR-202608-0002",
                Etat = "10",
                StatutPaiement = "PAID",
                StatutVoirie = "NON_REQUISE",
                ListDocument = CreateSampleDocuments(includeVoirie: true, voirieUploaded: false)
            };

            var calculated = BranchementDocumentStatuses.Calculate(demand);

            Assert.Equal(BranchementDocumentStatuses.DocumentsComplete, calculated);
        }

        [Fact]
        public void ScenarioC_StatutVoirieRequise_VoirieNotUploaded_ShouldBeAfterSurveyDocumentsPending()
        {
            var demand = new ObjetMetier.Branchement.Branchement
            {
                NumeroDemande = "BR-202608-0003",
                Etat = "3",
                StatutPaiement = null,
                StatutVoirie = VoirieStatuses.Requise,
                ListDocument = CreateSampleDocuments(includeVoirie: true, voirieUploaded: false)
            };

            var calculated = BranchementDocumentStatuses.Calculate(demand);

            // StatutVoirie is REQUISE => DEMANDE_VOIRIE is missing
            Assert.Equal(BranchementDocumentStatuses.AfterSurveyDocumentsPending, calculated);
        }

        [Fact]
        public void ScenarioD_StatutVoirieSoumise_VoirieUploaded_ShouldBeComplete()
        {
            var demand = new ObjetMetier.Branchement.Branchement
            {
                NumeroDemande = "BR-202608-0004",
                Etat = "3",
                StatutVoirie = VoirieStatuses.Soumise,
                ListDocument = CreateSampleDocuments(includeVoirie: true, voirieUploaded: true)
            };

            var calculated = BranchementDocumentStatuses.Calculate(demand);

            Assert.Equal(BranchementDocumentStatuses.DocumentsComplete, calculated);
        }

        [Fact]
        public void ScenarioE_StatutVoirieValidee_VoirieUploaded_ShouldBeComplete()
        {
            var demand = new ObjetMetier.Branchement.Branchement
            {
                NumeroDemande = "BR-202608-0005",
                Etat = "3",
                StatutPaiement = "PAID",
                StatutVoirie = VoirieStatuses.Validee,
                ListDocument = CreateSampleDocuments(includeVoirie: true, voirieUploaded: true)
            };

            var calculated = BranchementDocumentStatuses.Calculate(demand);

            Assert.Equal(BranchementDocumentStatuses.DocumentsComplete, calculated);
        }

        [Fact]
        public void ScenarioF_StatutVoirieRefusee_ReUploadRequired_ShouldBeAfterSurveyDocumentsPending()
        {
            var demand = new ObjetMetier.Branchement.Branchement
            {
                NumeroDemande = "BR-202608-0006",
                Etat = "3",
                StatutVoirie = VoirieStatuses.Refusee,
                MotifRejetVoirie = "Plan illisible",
                ListDocument = CreateSampleDocuments(includeVoirie: true, voirieUploaded: false)
            };

            var calculated = BranchementDocumentStatuses.Calculate(demand);

            Assert.Equal(BranchementDocumentStatuses.AfterSurveyDocumentsPending, calculated);
        }

        [Fact]
        public void ScenarioG_MissingInitialDocuments_TakesPrecedenceOverVoirie()
        {
            var demand = new ObjetMetier.Branchement.Branchement
            {
                NumeroDemande = "BR-202608-0007",
                Etat = "1",
                StatutVoirie = VoirieStatuses.Requise,
                ListDocument = new List<BranchementDocument>
                {
                    new BranchementDocument
                    {
                        Code = "CIN",
                        Stage = "INITIAL",
                        IsRequired = true,
                        IsUploaded = false // Missing initial
                    },
                    new BranchementDocument
                    {
                        Code = "DEMANDE_VOIRIE",
                        Stage = "AFTER_SURVEY",
                        IsRequired = true,
                        IsUploaded = false
                    }
                }
            };

            var calculated = BranchementDocumentStatuses.Calculate(demand);

            // Missing initial takes priority
            Assert.Equal(BranchementDocumentStatuses.InitialDocumentsPending, calculated);
        }
    }
}
