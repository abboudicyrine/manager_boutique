using GMF.GestionMetierGmf.PaiementDevis;
using IGestionMetier.PaiementDevis;
using Microsoft.Extensions.Logging;
using MongoDB.Driver;
using ObjetMetier;
using BranchementEntity = ObjetMetier.Branchement.Branchement;
using ObjetMetier.PaiementDevis;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace GestionMetier.PaiementDevis
{
    public class GestionDevisSynchronisation : IGestionDevisSynchronisation
    {
        private readonly MongoRepository _repository;
        private readonly IGestionGmfDevisBranchement _oracleReader;
        private readonly ILogger<GestionDevisSynchronisation> _logger;

        public GestionDevisSynchronisation(
            MongoRepository repository,
            IGestionGmfDevisBranchement oracleReader = null,
            ILogger<GestionDevisSynchronisation> logger = null)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _oracleReader = oracleReader ?? new GestionGmfDevisBranchement();
            _logger = logger;
        }

        public DevisSyncResult SynchroniserDevis(string targetLogin = null, CancellationToken cancellationToken = default)
        {
            return SynchroniserDevisAsync(targetLogin, cancellationToken).GetAwaiter().GetResult();
        }

        public async Task<DevisSyncResult> SynchroniserDevisAsync(string targetLogin = null, CancellationToken cancellationToken = default)
        {
            var result = new DevisSyncResult();
            _logger?.LogInformation("Début synchronisation des devis SIC (Mode: {Mode})", 
                string.IsNullOrEmpty(targetLogin) ? "GLOBAL" : "USER " + targetLogin);

            List<SicDevisBranchementRow> oracleRows;
            try
            {
                if (!string.IsNullOrWhiteSpace(targetLogin))
                {
                    oracleRows = await _oracleReader.ListDevisByUserDepuisGmfAsync(targetLogin.Trim(), cancellationToken);
                }
                else
                {
                    oracleRows = await _oracleReader.ListAllDevisDepuisGmfAsync(cancellationToken);
                }
            }
            catch (Exception ex)
            {
                _logger?.LogError(ex, "Échec lors de la lecture d'Oracle GMF_CRM.V_PORT_DEVIS_BRANCHEMENT.");
                result.Success = false;
                result.ErrorMessage = ex.Message;
                throw;
            }

            result.OracleRowsRead = oracleRows?.Count ?? 0;
            if (oracleRows == null || oracleRows.Count == 0)
            {
                _logger?.LogInformation("Aucune ligne de devis retournée par la vue Oracle GMF_CRM.V_PORT_DEVIS_BRANCHEMENT.");
                return result;
            }

            // 1. Preload matching Branchements from Mongo
            var distinctNumDos = oracleRows
                .Where(r => !string.IsNullOrWhiteSpace(r.NumDos))
                .Select(r => r.NumDos.Trim())
                .Distinct()
                .ToList();

            var branchementsFilter = Builders<BranchementEntity>.Filter.In(b => b.NumeroPrestationSic, distinctNumDos);
            var matchingBranchements = await _repository.branchements.Find(branchementsFilter).ToListAsync(cancellationToken);

            var branchementsByNumDos = matchingBranchements
                .Where(b => !string.IsNullOrWhiteSpace(b.NumeroPrestationSic))
                .GroupBy(b => b.NumeroPrestationSic.Trim())
                .ToDictionary(g => g.Key, g => g.ToList(), StringComparer.Ordinal);

            // 2. Preload existing quotes from Mongo devis
            var distinctSicDevisIds = oracleRows
                .Where(r => !string.IsNullOrWhiteSpace(r.IdDevis))
                .Select(r => r.IdDevis.Trim())
                .Distinct()
                .ToList();

            var existingDevisFilter = Builders<Devis>.Filter.In(d => d.SicDevisId, distinctSicDevisIds);
            var existingDevisList = await _repository.devis.Find(existingDevisFilter).ToListAsync(cancellationToken);
            var existingDevisMap = existingDevisList.ToDictionary(d => d.SicDevisId, StringComparer.Ordinal);

            var now = DateTime.UtcNow;
            var bulkOps = new List<WriteModel<Devis>>();
            var successfullyProcessedQuotes = new List<Devis>();

            // 3. Process each Oracle row
            foreach (var row in oracleRows)
            {
                try
                {
                    if (string.IsNullOrWhiteSpace(row.IdDevis))
                    {
                        _logger?.LogWarning("Ligne devis Oracle ignorée : ID_DEVIS est vide.");
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(row.NumDos))
                    {
                        _logger?.LogWarning("Devis non résolu (NUM_DOS vide) : SicDevisId={SicDevisId}, RefDevis={RefDevis}, Usr={Usr}",
                            row.IdDevis, row.RefDevis, row.Usr);
                        result.QuotesUnresolved++;
                        continue;
                    }

                    var sicDevisId = row.IdDevis.Trim();
                    var numDos = row.NumDos.Trim();
                    var oracleUsr = row.Usr?.Trim();

                    // CASE B - No Branchement found
                    if (!branchementsByNumDos.TryGetValue(numDos, out var matches) || matches == null || matches.Count == 0)
                    {
                        _logger?.LogWarning("Devis non résolu (aucun Branchement) : SicDevisId={SicDevisId}, RefDevis={RefDevis}, NumDos={NumDos}, Usr={Usr}",
                            sicDevisId, row.RefDevis, numDos, oracleUsr);
                        result.QuotesUnresolved++;
                        continue;
                    }

                    BranchementEntity selectedBranchement = null;

                    if (matches.Count == 1)
                    {
                        var singleMatch = matches[0];
                        // Verify citizen consistency if both have username
                        if (!string.IsNullOrEmpty(oracleUsr) && !string.IsNullOrEmpty(singleMatch.Usr) &&
                            !string.Equals(oracleUsr, singleMatch.Usr.Trim(), StringComparison.OrdinalIgnoreCase))
                        {
                            _logger?.LogWarning("Incohérence citoyen : Oracle USR={OracleUsr} ne correspond pas au Branchement USR={BranchementUsr} pour NumDos={NumDos}, SicDevisId={SicDevisId}. Quote ignoré.",
                                oracleUsr, singleMatch.Usr, numDos, sicDevisId);
                            result.QuotesAmbiguous++;
                            continue;
                        }
                        selectedBranchement = singleMatch;
                    }
                    else
                    {
                        // CASE C - Multiple Branchements found for same NumeroPrestationSic
                        var userMatches = !string.IsNullOrEmpty(oracleUsr)
                            ? matches.Where(b => string.Equals(b.Usr?.Trim(), oracleUsr, StringComparison.OrdinalIgnoreCase)).ToList()
                            : new List<BranchementEntity>();

                        if (userMatches.Count == 1)
                        {
                            selectedBranchement = userMatches[0];
                        }
                        else
                        {
                            _logger?.LogError("Intégrité des données : plusieurs Branchements trouvés pour NumeroPrestationSic={NumDos} (Count={Count}). Quote SicDevisId={SicDevisId} ignoré.",
                                numDos, matches.Count, sicDevisId);
                            result.QuotesAmbiguous++;
                            continue;
                        }
                    }

                    // CASE A - One exact Branchement resolved
                    var isExisting = existingDevisMap.ContainsKey(sicDevisId);
                    if (isExisting)
                    {
                        result.QuotesUpdated++;
                    }
                    else
                    {
                        result.QuotesInserted++;
                    }

                    var typeDevis = DevisTypeMapping.MapOracleLibToTypeDevis(row.LibDevis);
                    DateTime? dateExp = row.DteDevis != DateTime.MinValue ? row.DteDevis.AddDays(90) : (DateTime?)null;

                    var devisItem = new Devis
                    {
                        SicDevisId = sicDevisId,
                        ReferenceDevis = row.RefDevis?.Trim(),
                        TypeDevis = typeDevis,
                        LibelleDevisSic = row.LibDevis?.Trim(),
                        Montant = row.MntDevis,
                        Devise = "TND",
                        DateDevis = row.DteDevis,
                        DateExpiration = dateExp,
                        NumeroPrestationSic = numDos,
                        BranchementId = selectedBranchement.Id,
                        ReferenceDemande = selectedBranchement.NumeroDemande?.Trim(),
                        CitizenLogin = selectedBranchement.Usr?.Trim() ?? oracleUsr,
                        NomDossier = row.NomDos?.Trim(),
                        NuxeoPath = row.AllPath?.Trim(),
                        DroitFacilite = row.DroitFacilite?.Trim(),
                        SyncedAtUtc = now,
                        SicUpdatedAtUtc = row.DteDevis != DateTime.MinValue ? row.DteDevis : (DateTime?)null,
                        IsActive = true
                    };

                    successfullyProcessedQuotes.Add(devisItem);

                    var filter = Builders<Devis>.Filter.Eq(d => d.SicDevisId, sicDevisId);
                    var update = Builders<Devis>.Update
                        .Set(d => d.ReferenceDevis, devisItem.ReferenceDevis)
                        .Set(d => d.TypeDevis, devisItem.TypeDevis)
                        .Set(d => d.LibelleDevisSic, devisItem.LibelleDevisSic)
                        .Set(d => d.Montant, devisItem.Montant)
                        .Set(d => d.Devise, devisItem.Devise)
                        .Set(d => d.DateDevis, devisItem.DateDevis)
                        .Set(d => d.DateExpiration, devisItem.DateExpiration)
                        .Set(d => d.NumeroPrestationSic, devisItem.NumeroPrestationSic)
                        .Set(d => d.BranchementId, devisItem.BranchementId)
                        .Set(d => d.ReferenceDemande, devisItem.ReferenceDemande)
                        .Set(d => d.CitizenLogin, devisItem.CitizenLogin)
                        .Set(d => d.NomDossier, devisItem.NomDossier)
                        .Set(d => d.NuxeoPath, devisItem.NuxeoPath)
                        .Set(d => d.DroitFacilite, devisItem.DroitFacilite)
                        .Set(d => d.SyncedAtUtc, now)
                        .Set(d => d.SicUpdatedAtUtc, devisItem.SicUpdatedAtUtc)
                        .SetOnInsert(d => d.IsActive, true)
                        .SetOnInsert(d => d.IsExpired, false)
                        .SetOnInsert(d => d.ValidatedByOffice, false)
                        .SetOnInsert(d => d.DateValidationOffice, null)
                        .SetOnInsert(d => d.IsPaid, false)
                        .SetOnInsert(d => d.PaidAtUtc, null)
                        .SetOnInsert(d => d.PaymentTransactionId, null);

                    bulkOps.Add(new UpdateOneModel<Devis>(filter, update) { IsUpsert = true });
                }
                catch (Exception rowEx)
                {
                    _logger?.LogError(rowEx, "Erreur lors du traitement de la ligne devis SicDevisId={IdDevis}", row.IdDevis);
                }
            }

            // 4. Execute bulk write
            if (bulkOps.Count > 0)
            {
                await _repository.devis.BulkWriteAsync(bulkOps, new BulkWriteOptions { IsOrdered = false }, cancellationToken);
            }

            // 5. Handle recalculated quotes: deactivate older quotes of the SAME type for the same NumeroPrestationSic
            foreach (var q in successfullyProcessedQuotes)
            {
                if (q.TypeDevis == DevisTypeMapping.FullWorks || q.TypeDevis == DevisTypeMapping.TechnicalSupport)
                {
                    var olderQuotesFilter = Builders<Devis>.Filter.And(
                        Builders<Devis>.Filter.Eq(d => d.NumeroPrestationSic, q.NumeroPrestationSic),
                        Builders<Devis>.Filter.Eq(d => d.TypeDevis, q.TypeDevis),
                        Builders<Devis>.Filter.Ne(d => d.SicDevisId, q.SicDevisId),
                        Builders<Devis>.Filter.Eq(d => d.IsActive, true),
                        Builders<Devis>.Filter.Lt(d => d.DateDevis, q.DateDevis)
                    );

                    var deactivationUpdate = Builders<Devis>.Update
                        .Set(d => d.IsActive, false)
                        .Set(d => d.SyncedAtUtc, now);

                    var deactivateResult = await _repository.devis.UpdateManyAsync(olderQuotesFilter, deactivationUpdate, cancellationToken: cancellationToken);
                    if (deactivateResult.ModifiedCount > 0)
                    {
                        result.QuotesRecalculatedDeactivated += (int)deactivateResult.ModifiedCount;
                        _logger?.LogInformation("Quote recalculé détecté : {Count} ancien(s) devis {TypeDevis} désactivé(s) pour NumDos={NumDos} suite au nouveau devis SicDevisId={NewId}",
                            deactivateResult.ModifiedCount, q.TypeDevis, q.NumeroPrestationSic, q.SicDevisId);
                    }
                }
            }

            _logger?.LogInformation("Fin synchronisation devis SIC : Lus={Read}, Insérés={Inserted}, Mis à jour={Updated}, Non résolus={Unresolved}, Ambigus={Ambiguous}, Recalculés désactivés={Recalc}",
                result.OracleRowsRead, result.QuotesInserted, result.QuotesUpdated, result.QuotesUnresolved, result.QuotesAmbiguous, result.QuotesRecalculatedDeactivated);

            return result;
        }
    }
}
