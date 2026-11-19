using System;
using System.Linq;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using IGestionMetier;
using MongoDB.Driver;
using ObjetMetier;

namespace GestionMetier
{
    public class GestionCodeArrondissement : IGestionCodeArrondissement
    {
        private readonly MongoRepository _repository;
        private static readonly Regex ArrondissementCodeRegex = new Regex(@"^[0-9]{4,10}$", RegexOptions.Compiled);

        public GestionCodeArrondissement(MongoRepository repository)
        {
            _repository = repository;
        }

        private bool IsValidCodeArrondissement(string value)
        {
            if (string.IsNullOrEmpty(value)) return false;
            return ArrondissementCodeRegex.IsMatch(value);
        }

        public async Task<CodeArrondissementResolutionResult> ResolveByPostalCodeAsync(string codePostal)
        {
            if (string.IsNullOrWhiteSpace(codePostal))
            {
                return new CodeArrondissementResolutionResult
                {
                    Success = false,
                    Message = "Code postal vide ou invalide."
                };
            }

            // 1. Normalize: trim spaces, allow digits only
            var normalized = codePostal.Trim();
            normalized = Regex.Replace(normalized, @"[^\d]", "");

            if (string.IsNullOrEmpty(normalized))
            {
                return new CodeArrondissementResolutionResult
                {
                    Success = false,
                    Message = "Code postal non valide (doit contenir des chiffres)."
                };
            }

            // 2. Search active exact match
            var filter = Builders<CodeArrondissement>.Filter.And(
                Builders<CodeArrondissement>.Filter.Eq(c => c.CodePostal, normalized),
                Builders<CodeArrondissement>.Filter.Eq(c => c.IsActive, true)
            );

            var matches = await _repository.codeArrondissements.Find(filter).ToListAsync();
            if (matches != null && matches.Any())
            {
                // If there are multiple active matches, get the first one or the one marked as default.
                var match = matches.FirstOrDefault(m => m.IsDefault) ?? matches.First();
                
                // Validate match arrondissement value
                if (!IsValidCodeArrondissement(match.CodeArrondissementValue))
                {
                    Console.WriteLine($"[Error] Found invalid non-numeric CodeArrondissementValue: '{match.CodeArrondissementValue}' for CodePostal: '{normalized}'");
                    return new CodeArrondissementResolutionResult
                    {
                        Success = false,
                        Message = "Erreur de configuration: code arrondissement invalide."
                    };
                }

                return new CodeArrondissementResolutionResult
                {
                    Success = true,
                    CodePostal = normalized,
                    CodeArrondissement = match.CodeArrondissementValue,
                    LibelleArrondissementFr = match.LibelleArrondissementFr,
                    LibelleArrondissementAr = match.LibelleArrondissementAr,
                    UsedDefault = false,
                    Source = "POSTAL_CODE"
                };
            }

            // 3. Search active default match
            var defaultFilter = Builders<CodeArrondissement>.Filter.And(
                Builders<CodeArrondissement>.Filter.Eq(c => c.IsDefault, true),
                Builders<CodeArrondissement>.Filter.Eq(c => c.IsActive, true)
            );

            var defaultMatch = await _repository.codeArrondissements.Find(defaultFilter).FirstOrDefaultAsync();
            if (defaultMatch != null)
            {
                if (!IsValidCodeArrondissement(defaultMatch.CodeArrondissementValue))
                {
                    Console.WriteLine($"[Error] Default CodeArrondissementValue is invalid: '{defaultMatch.CodeArrondissementValue}'");
                    return new CodeArrondissementResolutionResult
                    {
                        Success = false,
                        Message = "Erreur de configuration: code arrondissement par défaut invalide."
                    };
                }

                return new CodeArrondissementResolutionResult
                {
                    Success = true,
                    CodePostal = normalized,
                    CodeArrondissement = defaultMatch.CodeArrondissementValue,
                    LibelleArrondissementFr = defaultMatch.LibelleArrondissementFr,
                    LibelleArrondissementAr = defaultMatch.LibelleArrondissementAr,
                    UsedDefault = true,
                    Source = "DEFAULT",
                    Message = "Aucun arrondissement spécifique trouvé. L'arrondissement par défaut a été appliqué."
                };
            }

            // 4. Fail safely if no exact and no default mapping
            return new CodeArrondissementResolutionResult
            {
                Success = false,
                Message = "Configuration manquante: aucun arrondissement et aucun arrondissement par défaut configuré."
            };
        }

        public async Task SeedIfEmptyAsync()
        {
            try
            {
                // Validate all seeds on startup and log invalid configurations clearly
                var seeds = CodeArrondissementConfiguration.GetSeeds();
                foreach (var seed in seeds)
                {
                    if (!IsValidCodeArrondissement(seed.CodeArrondissementValue))
                    {
                        Console.WriteLine($"[Error] Startup validation failed for seed record: CodePostal='{seed.CodePostal}', CodeArrondissementValue='{seed.CodeArrondissementValue}' is non-numeric.");
                    }
                }

                var count = await _repository.codeArrondissements.CountDocumentsAsync(new MongoDB.Bson.BsonDocument());
                if (count == 0)
                {
                    await _repository.codeArrondissements.InsertManyAsync(seeds);
                    await CreateIndexesAsync();
                }
                else
                {
                    // Detect and log duplicate default records if any
                    var defaults = await _repository.codeArrondissements.Find(c => c.IsDefault && c.IsActive).ToListAsync();
                    if (defaults.Count > 1)
                    {
                        Console.WriteLine($"[Warning] Multiple active default arrondissement configurations detected: {defaults.Count}");
                    }
                }
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Error] CodeArrondissement seeding failed: {ex.Message}");
            }
        }

        public async Task SynchronizeTestSeedsAsync()
        {
            try
            {
                var seeds = CodeArrondissementConfiguration.GetSeeds();
                
                // 1. Startup validation of the config seeds
                foreach (var seed in seeds)
                {
                    if (!IsValidCodeArrondissement(seed.CodeArrondissementValue))
                    {
                        Console.WriteLine($"[Error] Startup validation failed: config seed value for CodePostal '{seed.CodePostal}' is non-numeric: '{seed.CodeArrondissementValue}'");
                    }
                }

                // 2. Synchronize config seeds with MongoDB collection
                foreach (var seed in seeds)
                {
                    var filter = Builders<CodeArrondissement>.Filter.Eq(c => c.CodePostal, seed.CodePostal);
                    var existing = await _repository.codeArrondissements.Find(filter).FirstOrDefaultAsync();

                    if (existing == null)
                    {
                        // Insert if absent
                        await _repository.codeArrondissements.InsertOneAsync(seed);
                    }
                    else if (existing.Source == "TEST" && !IsValidCodeArrondissement(existing.CodeArrondissementValue))
                    {
                        // If existing Source = TEST and CodeArrondissementValue is invalid, update it to seed value
                        var update = Builders<CodeArrondissement>.Update
                            .Set(c => c.CodeArrondissementValue, seed.CodeArrondissementValue)
                            .Set(c => c.LibelleArrondissementFr, seed.LibelleArrondissementFr)
                            .Set(c => c.LibelleArrondissementAr, seed.LibelleArrondissementAr)
                            .Set(c => c.Gouvernorat, seed.Gouvernorat)
                            .Set(c => c.Delegation, seed.Delegation)
                            .Set(c => c.IsDefault, seed.IsDefault)
                            .Set(c => c.IsActive, seed.IsActive)
                            .Set(c => c.DateModification, DateTime.UtcNow);

                        await _repository.codeArrondissements.UpdateOneAsync(filter, update);
                    }
                    // otherwise preserve existing record (manually modified or source = OFFICIAL/MANUAL is untouched)
                }

                // 3. Verify exactly one active default
                var activeDefaults = await _repository.codeArrondissements.Find(c => c.IsDefault && c.IsActive).ToListAsync();
                if (activeDefaults.Count != 1)
                {
                    Console.WriteLine($"[Warning] Exactly one active default is required. Found {activeDefaults.Count} active defaults.");
                }

                // 4. Verify default code is numeric
                foreach (var def in activeDefaults)
                {
                    if (!IsValidCodeArrondissement(def.CodeArrondissementValue))
                    {
                        Console.WriteLine($"[Error] Default record has non-numeric CodeArrondissementValue: '{def.CodeArrondissementValue}'");
                    }
                }

                // 5. Create/verify indexes
                await CreateIndexesAsync();
            }
            catch (Exception ex)
            {
                Console.WriteLine($"[Error] CodeArrondissement synchronization failed: {ex.Message}");
            }
        }

        private async Task CreateIndexesAsync()
        {
            var indexKeysDefinition = Builders<CodeArrondissement>.IndexKeys.Combine(
                Builders<CodeArrondissement>.IndexKeys.Ascending(c => c.CodePostal),
                Builders<CodeArrondissement>.IndexKeys.Ascending(c => c.IsActive)
            );
            var indexModel = new CreateIndexModel<CodeArrondissement>(indexKeysDefinition);
            await _repository.codeArrondissements.Indexes.CreateOneAsync(indexModel);

            var defaultIndexKeys = Builders<CodeArrondissement>.IndexKeys.Combine(
                Builders<CodeArrondissement>.IndexKeys.Ascending(c => c.IsDefault),
                Builders<CodeArrondissement>.IndexKeys.Ascending(c => c.IsActive)
            );
            var defaultIndexModel = new CreateIndexModel<CodeArrondissement>(defaultIndexKeys);
            await _repository.codeArrondissements.Indexes.CreateOneAsync(defaultIndexModel);
        }
    }
}
