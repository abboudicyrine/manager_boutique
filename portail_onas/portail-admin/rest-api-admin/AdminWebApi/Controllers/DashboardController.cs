using System;
using System.Security.Claims;
using System.Text.Json.Serialization;
using System.Collections.Generic;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using System.Diagnostics;

namespace AdminWebApi.Controllers
{
    using ObjetMetier.Branchement;
    using BranchementEntity = ObjetMetier.Branchement.Branchement;
    [Produces("application/json")]
    [Route("api/[controller]"), AllowAnonymous]
    public class DashboardController : ControllerBase
    {
        private readonly ILogger<DashboardController> _logger;
        private readonly MongoRepository _repository = null;

        public DashboardController(ILogger<DashboardController> logger, IOptions<Settings> settings)
        {
            _logger = logger;
            _repository = new MongoRepository(settings);
        }

        [HttpGet, Route("statistics"), AllowAnonymous]
        public IActionResult GetStatistics()
        {
            try
            {
                _logger.LogInformation("Dashboard statistics query started.");
                var stopwatch = Stopwatch.StartNew();

                _logger.LogInformation("Citizen query started.");
                var citizenStopwatch = Stopwatch.StartNew();
                var totalCitizens = _repository.utilisateurs.CountDocuments(Builders<Utilisateur>.Filter.Empty);
                citizenStopwatch.Stop();
                _logger.LogInformation("Citizen query completed in {ElapsedMs} ms: {Count}", citizenStopwatch.ElapsedMilliseconds, totalCitizens);

                _logger.LogInformation("BranchementEntity query started.");
                var submittedStopwatch = Stopwatch.StartNew();
                var submittedFilter = Builders<BranchementEntity>.Filter.Ne(x => x.Etat, "0") &
                                      Builders<BranchementEntity>.Filter.Ne(x => x.Etat, "1");
                var totalSubmittedRequests = _repository.branchements.CountDocuments(submittedFilter);
                submittedStopwatch.Stop();
                _logger.LogInformation("Submitted requests query completed in {ElapsedMs} ms: {Count}", submittedStopwatch.ElapsedMilliseconds, totalSubmittedRequests);

                _logger.LogInformation("Pending query started.");
                long? totalPendingRequests = null;
                var pendingStopwatch = Stopwatch.StartNew();
                try
                {
                    var pendingFilter = Builders<BranchementEntity>.Filter.Eq(x => x.Etat, "2");
                    totalPendingRequests = _repository.branchements.CountDocuments(pendingFilter);
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to load total pending requests.");
                }
                pendingStopwatch.Stop();
                _logger.LogInformation("Pending requests query completed in {ElapsedMs} ms: {Count}", pendingStopwatch.ElapsedMilliseconds, totalPendingRequests ?? 0);

                _logger.LogInformation("Documents query started.");
                long? totalUploadedDocuments = null;
                var documentsStopwatch = Stopwatch.StartNew();
                try
                {
                    var documentFilter = Builders<BranchementEntity>.Filter.Ne(x => x.Etat, "0") &
                                          Builders<BranchementEntity>.Filter.Ne(x => x.Etat, "1") &
                                          Builders<BranchementEntity>.Filter.Ne(x => x.ListDocument, null);

                    var docAggregate = _repository.branchements.Aggregate()
                        .Match(documentFilter)
                        .Unwind("ListDocument")
                        .Match(Builders<BsonDocument>.Filter.Or(
                            Builders<BsonDocument>.Filter.Eq("ListDocument.IsUploaded", true),
                            Builders<BsonDocument>.Filter.Ne("ListDocument.FilePath", BsonNull.Value) &
                            Builders<BsonDocument>.Filter.Ne("ListDocument.FilePath", "")
                        ))
                        .Count();

                    var docResult = docAggregate.FirstOrDefault();
                    if (docResult != null)
                    {
                        totalUploadedDocuments = docResult.Count;
                    }
                    else
                    {
                        totalUploadedDocuments = 0;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to load total uploaded documents.");
                }
                documentsStopwatch.Stop();
                _logger.LogInformation("Documents query completed in {ElapsedMs} ms: {Count}", documentsStopwatch.ElapsedMilliseconds, totalUploadedDocuments ?? 0);

             /*    _logger.LogInformation("Payments query started.");
                double? totalPaymentsAmount = null;
                var paymentsStopwatch = Stopwatch.StartNew();
                try
                {
                    var project = new BsonDocument("$project", new BsonDocument("Amount", new BsonDocument("$convert", new BsonDocument
                    {
                        { "input", "$Montant" },
                        { "to", "double" },
                        { "onError", 0.0 },
                        { "onNull", 0.0 }
                    })));

                    var group = new BsonDocument("$group", new BsonDocument
                    {
                        { "_id", BsonNull.Value },
                        { "Total", new BsonDocument("$sum", "$Amount") }
                    });

                    var result = _repository.encaissements.Aggregate<BsonDocument>(new[] {
                        new BsonDocument("$match", new BsonDocument("Etat", "1")),
                        project,
                        group
                    }).FirstOrDefault();

                    if (result != null && result.Contains("Total"))
                    {
                        totalPaymentsAmount = Convert.ToDouble(result["Total"]);
                    }
                    else
                    {
                        totalPaymentsAmount = 0.0;
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to load total payments amount.");
                }
                paymentsStopwatch.Stop();
                _logger.LogInformation("Payments query completed in {ElapsedMs} ms: {Count}", paymentsStopwatch.ElapsedMilliseconds, totalPaymentsAmount ?? 0);
 */
                _logger.LogInformation("Recent requests query started.");
                List<RecentBranchementRequestDto> recentRequests = null;
                var recentStopwatch = Stopwatch.StartNew();
                try
                {
                    var projection = Builders<BranchementEntity>.Projection
                        .Include(x => x.NumeroDemande)
                        .Include(x => x.Name)
                        .Include(x => x.FName)
                        .Include(x => x.LName)
                        .Include(x => x.CodeArrondissement)
                        .Include(x => x.DateCreation)
                        .Include(x => x.Etat)
                        .Include(x => x.Usr);

                    var recentList = _repository.branchements.Find(submittedFilter)
                        .Project<BranchementEntity>(projection)
                        .Sort(Builders<BranchementEntity>.Sort.Descending(x => x.DateCreation))
                        .Limit(5)
                        .ToList();

                    recentRequests = new List<RecentBranchementRequestDto>();
                    foreach (var b in recentList)
                    {
                        string prenom = b.FName?.Trim();
                        string nom = b.LName?.Trim();
                        string demandeur = !string.IsNullOrWhiteSpace(b.Name)
                            ? b.Name.Trim()
                            : $"{prenom} {nom}".Trim();

                        if (string.IsNullOrWhiteSpace(demandeur) && !string.IsNullOrEmpty(b.Usr))
                        {
                            var citizen = _repository.utilisateurs.Find(u => u.Login == b.Usr).Project(u => new { u.Name, u.FName, u.LName }).FirstOrDefault();
                            if (citizen != null)
                            {
                                prenom = citizen.FName?.Trim();
                                nom = citizen.LName?.Trim();
                                demandeur = !string.IsNullOrWhiteSpace(citizen.Name)
                                    ? citizen.Name.Trim()
                                    : $"{prenom} {nom}".Trim();
                            }
                        }

                        if (string.IsNullOrWhiteSpace(demandeur))
                        {
                            demandeur = "-";
                        }

                        string arrLabel = b.CodeArrondissement;
                        if (!string.IsNullOrEmpty(b.CodeArrondissement))
                        {
                            var arr = _repository.codePostalArrondissements.Find(a => a.CodePostal == b.CodeArrondissement).FirstOrDefault();
                            if (arr != null)
                            {
                                arrLabel = arr.Arrondissement;
                            }
                        }

                        recentRequests.Add(new RecentBranchementRequestDto
                        {
                            Id = b.IdString,
                            RequestNumber = b.NumeroDemande,
                            CitizenName = demandeur,
                            Arrondissement = arrLabel,
                            DepositDate = b.DateCreation,
                            Status = MapEtatToStatus(b.Etat)
                        });
                    }
                }
                catch (Exception ex)
                {
                    _logger.LogError(ex, "Failed to load recent requests.");
                }
                recentStopwatch.Stop();
                _logger.LogInformation("Recent requests query completed in {ElapsedMs} ms: {Count}", recentStopwatch.ElapsedMilliseconds, recentRequests?.Count ?? 0);

                stopwatch.Stop();
                _logger.LogInformation("Dashboard completed in {ElapsedMs} ms", stopwatch.ElapsedMilliseconds);

                var response = new DashboardStatisticsDto
                {
                    TotalCitizens = totalCitizens,
                    TotalSubmittedBranchementRequests = totalSubmittedRequests,
                    TotalPendingRequests = totalPendingRequests,
                    TotalUploadedDocuments = totalUploadedDocuments,
                    //TotalPaymentsAmount = totalPaymentsAmount,
                    RecentRequests = recentRequests
                };

                return Ok(response);
            }
            catch (Exception ex)
            {
                _logger.LogError(
                    ex,
                    "Failed to load dashboard statistics"
                );

                return StatusCode(
                    StatusCodes.Status500InternalServerError,
                    new
                    {
                        message = "Unable to load dashboard statistics.",
                        correlationId = HttpContext.TraceIdentifier
                    }
                );
            }
        }

        private string MapEtatToStatus(string etat)
        {
            switch (etat)
            {
                case BranchementEtats.Brouillon: return "Brouillon";
                case BranchementEtats.AttentePiecesInitiales: return "En attente de pièces jointes";
                case BranchementEtats.EnCoursTraitement: return "En cours de traitement";
                case BranchementEtats.Validee: return "Validée";
                case BranchementEtats.Rejetee: return "Rejetée";
                case BranchementEtats.AttenteComplement: return "Complément demandé";
                case BranchementEtats.PaiementConfirme: return "Paiement confirmé";
                default: return "Brouillon";
            }
        }
    }

    public sealed class DashboardStatisticsDto
    {
        [JsonPropertyName("totalCitizens")]
        public long TotalCitizens { get; init; }

        [JsonPropertyName("totalSubmittedBranchementRequests")]
        public long TotalSubmittedBranchementRequests { get; init; }

        [JsonPropertyName("totalPendingRequests")]
        public long? TotalPendingRequests { get; init; }

        [JsonPropertyName("totalUploadedDocuments")]
        public long? TotalUploadedDocuments { get; init; }

       /*  [JsonPropertyName("totalPaymentsAmount")]
        public double? TotalPaymentsAmount { get; init; } */

        [JsonPropertyName("recentRequests")]
        public List<RecentBranchementRequestDto> RecentRequests { get; init; }
    }

    public sealed class RecentBranchementRequestDto
    {
        [JsonPropertyName("id")]
        public string Id { get; init; }

        [JsonPropertyName("requestNumber")]
        public string RequestNumber { get; init; }

        [JsonPropertyName("citizenName")]
        public string CitizenName { get; init; }

        [JsonPropertyName("arrondissement")]
        public string Arrondissement { get; init; }

        [JsonPropertyName("depositDate")]
        public string DepositDate { get; init; }

        [JsonPropertyName("status")]
        public string Status { get; init; }
    }
}
