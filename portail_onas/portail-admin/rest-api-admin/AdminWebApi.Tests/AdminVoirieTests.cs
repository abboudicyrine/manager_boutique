using System;
using System.Collections.Generic;
using System.Security.Claims;
using System.Threading.Tasks;
using AdminWebApi.Controllers;
using IGestionMetier;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Moq;
using ObjetMetier;
using ObjetMetier.Branchement;
using Xunit;

namespace AdminWebApi.Tests
{
    using BranchementEntity = ObjetMetier.Branchement.Branchement;

    public class AdminVoirieTests
    {
        private readonly Mock<IGestionBranchement> _mockGestionBranchement;
        private readonly Mock<IGestionBranchementNotification> _mockNotificationService;
        private readonly Mock<ILogger<BranchementController>> _mockLogger;
        private readonly IOptions<Settings> _settings;

        public AdminVoirieTests()
        {
            _mockGestionBranchement = new Mock<IGestionBranchement>();
            _mockNotificationService = new Mock<IGestionBranchementNotification>();
            _mockLogger = new Mock<ILogger<BranchementController>>();
            _settings = Options.Create(new Settings
            {
                Server = "localhost:27017",
                Database = "test_admin",
                User = "admin",
                Password = "pwd"
            });
        }

        private BranchementController CreateController(string adminLogin = "admin_agent_01")
        {
            var controller = new BranchementController(
                _mockLogger.Object,
                _mockGestionBranchement.Object,
                _settings,
                _mockNotificationService.Object
            );

            var user = new ClaimsPrincipal(new ClaimsIdentity(new[]
            {
                new Claim(ClaimTypes.NameIdentifier, adminLogin),
                new Claim(ClaimTypes.Name, adminLogin)
            }, "mock"));

            controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = user }
            };

            return controller;
        }

        [Fact]
        public async Task DemanderVoirie_WhenCalledByAdmin_ReturnsOkWithUpdatedStatus()
        {
            // Arrange
            var controller = CreateController("agent_test");
            var objId = MongoDB.Bson.ObjectId.GenerateNewId();
            var id = objId.ToString();
            var entity = new BranchementEntity
            {
                Id = objId,
                NumeroDemande = "BR-2026-101",
                Etat = "3",
                StatutVoirie = VoirieStatuses.Requise,
                Name = "Citoyen Test",
                Usr = "citoyen1@test.tn"
            };

            _mockGestionBranchement
                .Setup(g => g.DemanderVoirieAsync(id, "Travaux voirie nécessaires", "agent_test"))
                .ReturnsAsync(entity);

            var payload = new VoirieDemandePayload { Commentaire = "Travaux voirie nécessaires" };

            // Act
            var result = await controller.DemanderVoirie(id, payload);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<BranchementAdminDetailDto>(okResult.Value);
            Assert.Equal(VoirieStatuses.Requise, dto.StatutVoirie);
            _mockGestionBranchement.Verify(g => g.DemanderVoirieAsync(id, "Travaux voirie nécessaires", "agent_test"), Times.Once);
        }

        [Fact]
        public async Task ValiderVoirie_WhenCalledByAdmin_ReturnsOkWithUpdatedStatus()
        {
            // Arrange
            var controller = CreateController("agent_validator");
            var objId = MongoDB.Bson.ObjectId.GenerateNewId();
            var id = objId.ToString();
            var entity = new BranchementEntity
            {
                Id = objId,
                NumeroDemande = "BR-2026-102",
                Etat = "3",
                StatutVoirie = VoirieStatuses.Validee,
                DateValidationVoirie = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm")
            };

            _mockGestionBranchement
                .Setup(g => g.ValiderVoirieAsync(id, "Document conforme", "agent_validator"))
                .ReturnsAsync(entity);

            var payload = new VoirieActionPayload { Commentaire = "Document conforme" };

            // Act
            var result = await controller.ValiderVoirie(id, payload);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<BranchementAdminDetailDto>(okResult.Value);
            Assert.Equal(VoirieStatuses.Validee, dto.StatutVoirie);
            Assert.NotNull(dto.DateValidationVoirie);
            _mockGestionBranchement.Verify(g => g.ValiderVoirieAsync(id, "Document conforme", "agent_validator"), Times.Once);
        }

        [Fact]
        public async Task RefuserVoirie_WhenMotifIsEmpty_ReturnsBadRequest()
        {
            // Arrange
            var controller = CreateController("agent_test");
            var id = "demande_103";
            var payload = new VoirieRefusPayload { Motif = "   " };

            // Act
            var result = await controller.RefuserVoirie(id, payload);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequest.Value);
            _mockGestionBranchement.Verify(g => g.RefuserVoirieAsync(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()), Times.Never);
        }

        [Fact]
        public async Task RefuserVoirie_WhenValid_ReturnsOkWithRefusedStatusAndMotif()
        {
            // Arrange
            var controller = CreateController("agent_reviewer");
            var objId = MongoDB.Bson.ObjectId.GenerateNewId();
            var id = objId.ToString();
            var motif = "Document non visé par la commune";
            var entity = new BranchementEntity
            {
                Id = objId,
                NumeroDemande = "BR-2026-104",
                Etat = "3",
                StatutVoirie = VoirieStatuses.Refusee,
                MotifRejetVoirie = motif
            };

            _mockGestionBranchement
                .Setup(g => g.RefuserVoirieAsync(id, motif, "Commentaire interne", "agent_reviewer"))
                .ReturnsAsync(entity);

            var payload = new VoirieRefusPayload { Motif = motif, Commentaire = "Commentaire interne" };

            // Act
            var result = await controller.RefuserVoirie(id, payload);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<BranchementAdminDetailDto>(okResult.Value);
            Assert.Equal(VoirieStatuses.Refusee, dto.StatutVoirie);
            Assert.Equal(motif, dto.MotifRejetVoirie);
            _mockGestionBranchement.Verify(g => g.RefuserVoirieAsync(id, motif, "Commentaire interne", "agent_reviewer"), Times.Once);
        }

        [Fact]
        public async Task DemanderVoirie_OnPaidDemand_ReturnsOkWithUpdatedStatus()
        {
            // Arrange
            var controller = CreateController("agent_test");
            var objId = MongoDB.Bson.ObjectId.GenerateNewId();
            var id = objId.ToString();
            var entity = new BranchementEntity
            {
                Id = objId,
                NumeroDemande = "BR-202608-0001",
                Etat = "10",
                StatutPaiement = "PAID",
                StatutVoirie = VoirieStatuses.Requise,
                DateDemandeVoirie = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm"),
                Name = "Citoyen Payé",
                Usr = "citoyen_paid@test.tn"
            };

            _mockGestionBranchement
                .Setup(g => g.DemanderVoirieAsync(id, "Dossier payé - voirie requise", "agent_test"))
                .ReturnsAsync(entity);

            var payload = new VoirieDemandePayload { Commentaire = "Dossier payé - voirie requise" };

            // Act
            var result = await controller.DemanderVoirie(id, payload);

            // Assert
            var okResult = Assert.IsType<OkObjectResult>(result);
            var dto = Assert.IsType<BranchementAdminDetailDto>(okResult.Value);
            Assert.Equal(VoirieStatuses.Requise, dto.StatutVoirie);
            Assert.Equal("10", dto.Etat);
            Assert.Equal("PAID", dto.StatutPaiement);
            _mockGestionBranchement.Verify(g => g.DemanderVoirieAsync(id, "Dossier payé - voirie requise", "agent_test"), Times.Once);
        }

        [Fact]
        public async Task DemanderVoirie_WhenPaymentNotConfirmed_ReturnsBadRequest()
        {
            // Arrange
            var controller = CreateController("agent_test");
            var id = "demande_unpaid";
            _mockGestionBranchement
                .Setup(g => g.DemanderVoirieAsync(id, null, "agent_test"))
                .ThrowsAsync(new GestionMetier.Exceptions.BusinessException("PAYMENT_NOT_CONFIRMED", 400, "Le paiement du devis doit être confirmé."));

            var payload = new VoirieDemandePayload();

            // Act
            var result = await controller.DemanderVoirie(id, payload);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequest.Value);
        }

        [Fact]
        public async Task DemanderVoirie_WhenAlreadyValidated_ReturnsBadRequest()
        {
            // Arrange
            var controller = CreateController("agent_test");
            var id = "demande_validated";
            _mockGestionBranchement
                .Setup(g => g.DemanderVoirieAsync(id, null, "agent_test"))
                .ThrowsAsync(new GestionMetier.Exceptions.BusinessException("VOIRIE_ALREADY_VALIDATED", 400, "L'autorisation de voirie a déjà été validée."));

            var payload = new VoirieDemandePayload();

            // Act
            var result = await controller.DemanderVoirie(id, payload);

            // Assert
            var badRequest = Assert.IsType<BadRequestObjectResult>(result);
            Assert.NotNull(badRequest.Value);
        }
    }
}
