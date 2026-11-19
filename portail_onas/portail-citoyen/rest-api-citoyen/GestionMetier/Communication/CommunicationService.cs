using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Mail;
using System.Threading.Tasks;
using IGestionMetier.Communication;
using IGestionMetier.PaiementDevis;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Options;
using MongoDB.Bson;
using MongoDB.Driver;
using ObjetMetier;
using ObjetMetier.Communication;
using ObjetMetier.Notifications;

namespace GestionMetier.Communication
{
    public class CommunicationService : ICommunicationService
    {
        private readonly MongoRepository _repository;
        private readonly ISicQuoteProvider _sicQuoteProvider;
        private readonly IOptions<Settings> _settings;

        public CommunicationService(
            MongoRepository repository,
            ISicQuoteProvider sicQuoteProvider,
            IOptions<Settings> settings)
        {
            _repository = repository ?? throw new ArgumentNullException(nameof(repository));
            _sicQuoteProvider = sicQuoteProvider ?? throw new ArgumentNullException(nameof(sicQuoteProvider));
            _settings = settings ?? throw new ArgumentNullException(nameof(settings));
        }

        private void ValidateAdmin(string adminLogin, out Administrateur admin)
        {
            admin = _repository.administrateur.Find(a => a.Login == adminLogin).FirstOrDefault();
            if (admin == null || admin.Statut != "1")
            {
                throw new UnauthorizedAccessException("Administrateur non connecté ou inactif.");
            }

            bool hasAuthorizedRole = admin.Roles != null && (
                admin.Roles.Contains("1") || 
                admin.Roles.Contains("5") || 
                admin.Roles.Contains("ROLE_COMMUNICATION") ||
                admin.Roles.Contains("ROLE_AGENT_GUICHET")
            );

            if (!hasAuthorizedRole)
            {
                throw new UnauthorizedAccessException("Vous n'avez pas les autorisations nécessaires pour gérer les communications.");
            }
        }

        public async Task<PagedResultDto<CommunicationListItemDto>> SearchAsync(SearchCommunicationRequest request, string adminLogin)
        {
            ValidateAdmin(adminLogin, out _);

            var builder = Builders<CommunicationThread>.Filter;
            var filter = builder.Empty;

            if (!string.IsNullOrEmpty(request.Subject))
            {
                filter = builder.And(filter, builder.Regex(x => x.Subject, new BsonRegularExpression(request.Subject, "i")));
            }

            if (!string.IsNullOrEmpty(request.Citizen))
            {
                filter = builder.And(filter, builder.Regex(x => x.CitizenLogin, new BsonRegularExpression(request.Citizen, "i")));
            }

            if (!string.IsNullOrEmpty(request.Reference))
            {
                filter = builder.And(filter, builder.Regex(x => x.TargetReference, new BsonRegularExpression(request.Reference, "i")));
            }

            if (!string.IsNullOrEmpty(request.Type))
            {
                if (Enum.TryParse<CommunicationType>(request.Type, out var typeEnum))
                {
                    filter = builder.And(filter, builder.Eq(x => x.Type, typeEnum));
                }
            }

            if (!string.IsNullOrEmpty(request.Status))
            {
                if (Enum.TryParse<CommunicationStatus>(request.Status, out var statusEnum))
                {
                    filter = builder.And(filter, builder.Eq(x => x.Status, statusEnum));
                }
            }

            if (request.DateFrom.HasValue)
            {
                filter = builder.And(filter, builder.Gte(x => x.CreatedAtUtc, request.DateFrom.Value));
            }

            if (request.DateTo.HasValue)
            {
                filter = builder.And(filter, builder.Lte(x => x.CreatedAtUtc, request.DateTo.Value));
            }

            long totalCount = await _repository.communicationThreads.CountDocumentsAsync(filter);

            var threads = await _repository.communicationThreads.Find(filter)
                .SortByDescending(x => x.UpdatedAtUtc)
                .Skip((request.Page - 1) * request.PageSize)
                .Limit(request.PageSize)
                .ToListAsync();

            var items = new List<CommunicationListItemDto>();

            foreach (var t in threads)
            {
                var citizen = _repository.utilisateurs.Find(u => u.Login == t.CitizenLogin).FirstOrDefault();
                string citizenDisplayName = citizen != null ? citizen.Name : t.CitizenLogin;

                var lastMsg = await _repository.communicationMessages.Find(m => m.ThreadId == t.Id)
                    .SortByDescending(m => m.CreatedAtUtc)
                    .FirstOrDefaultAsync();

                items.Add(new CommunicationListItemDto
                {
                    Id = t.Id.ToString(),
                    Subject = t.Subject,
                    CitizenLogin = t.CitizenLogin,
                    CitizenDisplayName = citizenDisplayName,
                    TargetReference = t.TargetReference,
                    Type = t.Type.ToString(),
                    Status = t.Status.ToString(),
                    UpdatedAtUtc = t.UpdatedAtUtc,
                    LastMessageBody = lastMsg?.Body ?? string.Empty
                });
            }

            return new PagedResultDto<CommunicationListItemDto>
            {
                Items = items,
                Total = totalCount,
                Page = request.Page,
                PageSize = request.PageSize
            };
        }

        public async Task<CommunicationThreadDto> CreateAsync(CreateCommunicationRequest request, string adminLogin)
        {
            ValidateAdmin(adminLogin, out var admin);

            if (string.IsNullOrEmpty(request.Subject) || string.IsNullOrEmpty(request.Message))
            {
                throw new ArgumentException("Le sujet et le message sont obligatoires.");
            }

            if (!Enum.TryParse<CommunicationType>(request.Type, out var typeEnum))
            {
                throw new ArgumentException("Type de communication invalide.");
            }

            string citizenLogin = null;
            string targetReference = null;

            if (request.TargetType == "BRANCHEMENT")
            {
                if (!ObjectId.TryParse(request.TargetId, out ObjectId targetObjectId))
                {
                    throw new ArgumentException("Identifiant de branchement invalide.");
                }

                var branchement = _repository.branchements.Find(x => x.Id == targetObjectId).FirstOrDefault();
                if (branchement == null)
                {
                    throw new ArgumentException("Demande de branchement introuvable.");
                }

                citizenLogin = branchement.Usr;
                targetReference = branchement.NumeroDemande;

                // Validate Payment Context
                if (typeEnum == CommunicationType.PAYMENT)
                {
                    if (string.IsNullOrEmpty(request.QuoteId))
                    {
                        throw new ArgumentException("L'identifiant du devis est obligatoire pour une notification de paiement.");
                    }

                    if (!string.IsNullOrEmpty(branchement.NumeroPrestationSic))
                    {
                        var quotes = await _sicQuoteProvider.GetQuotesAsync(branchement.NumeroPrestationSic);
                        var targetQuote = quotes?.FirstOrDefault(q => q.IdDevis == request.QuoteId);
                        if (targetQuote == null)
                        {
                            throw new ArgumentException("Le devis spécifié est introuvable ou invalide dans le système SIC.");
                        }
                    }
                }
            }
            else
            {
                throw new ArgumentException("Type de cible non supporté actuellement.");
            }

            if (string.IsNullOrEmpty(citizenLogin))
            {
                throw new ArgumentException("Impossible de résoudre l'utilisateur citoyen pour cette demande.");
            }

            // Create Thread
            var thread = new CommunicationThread
            {
                Type = typeEnum,
                Subject = request.Subject,
                TargetType = request.TargetType,
                TargetId = request.TargetId,
                TargetReference = targetReference,
                CitizenLogin = citizenLogin,
                Status = CommunicationStatus.SENT,
                CreatedBy = new CreatedByInfo
                {
                    Id = admin.Id.ToString(),
                    Login = admin.Login,
                    DisplayName = admin.UserName
                },
                CreatedAtUtc = DateTime.UtcNow,
                UpdatedAtUtc = DateTime.UtcNow
            };

            if (typeEnum == CommunicationType.PAYMENT)
            {
                thread.PaymentContext = new PaymentContext
                {
                    DemandeId = request.TargetId,
                    QuoteId = request.QuoteId,
                    PaymentState = "WAITING_PAYMENT"
                };
            }

            await _repository.communicationThreads.InsertOneAsync(thread);

            // Create Message
            var message = new CommunicationMessage
            {
                ThreadId = thread.Id,
                SenderType = "AGENT",
                SenderLogin = admin.Login,
                SenderDisplayName = admin.UserName,
                Body = request.Message,
                CreatedAtUtc = DateTime.UtcNow,
                Attachments = new List<CommunicationAttachment>(),
                IsReadByCitizen = false,
                ReadByCitizenAtUtc = null
            };

            await _repository.communicationMessages.InsertOneAsync(message);

            // Create portal notification bridge
            var notification = new Notification
            {
                Usr = citizenLogin,
                SourceType = "PORTAIL",
                EventType = "COMMUNICATION_RECEIVED",
                ActionType = "OPEN_COMMUNICATION",
                ActionTargetId = thread.Id.ToString(),
                DemandeId = thread.TargetId,
                NumeroDemande = thread.TargetReference,
                TitleFr = "Nouveau message de l'ONAS",
                TitleAr = "رسالة جديدة من الديوان الوطني للتطهير",
                MessageFr = $"Une nouvelle communication concernant votre demande {thread.TargetReference} est disponible.",
                MessageAr = $"يوجد مراسلة جديدة بخصوص طلبكم رقم {thread.TargetReference}.",
                Message = $"Une nouvelle communication concernant votre demande {thread.TargetReference} est disponible.",
                Date = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm"),
                CreatedAt = DateTime.UtcNow,
                IsRead = false,
                ReadAt = null
            };
            await _repository.notifications.InsertOneAsync(notification);

            // Email Bridge
            var citizenUser = _repository.utilisateurs.Find(u => u.Login == citizenLogin).FirstOrDefault();
            if (citizenUser != null && !string.IsNullOrEmpty(citizenUser.Mail))
            {
                SendMailAlert(
                    citizenUser.Mail,
                    "ONAS - Nouveau message",
                    $"Bonjour,<br/><br/>Un nouveau message concernant votre dossier {thread.TargetReference} a été envoyé par l'ONAS.<br/>Veuillez vous connecter à votre portail citoyen pour le consulter."
                );
            }

            // Trace Audit
            TraceAudit(thread.Id.ToString(), thread.TargetReference, admin.Login, "AGENT", "COMMUNICATION_CREATED");

            return await GetThreadAsync(thread.Id.ToString(), admin.Login, true);
        }

        public async Task<CommunicationThreadDto> UpdateAsync(string id, UpdateCommunicationRequest request, string adminLogin)
        {
            ValidateAdmin(adminLogin, out _);

            if (!ObjectId.TryParse(id, out ObjectId threadId))
            {
                throw new ArgumentException("Identifiant de communication invalide.");
            }

            var thread = await _repository.communicationThreads.Find(x => x.Id == threadId).FirstOrDefaultAsync();
            if (thread == null)
            {
                throw new KeyNotFoundException("Fil de communication introuvable.");
            }

            if (thread.Status != CommunicationStatus.SENT || thread.ReadAtUtc.HasValue)
            {
                throw new InvalidOperationException("COMMUNICATION_ALREADY_READ");
            }

            thread.Subject = request.Subject;
            thread.UpdatedAtUtc = DateTime.UtcNow;
            await _repository.communicationThreads.ReplaceOneAsync(x => x.Id == thread.Id, thread);

            // Update the first message body as well
            var firstMsg = await _repository.communicationMessages.Find(x => x.ThreadId == thread.Id)
                .SortBy(x => x.CreatedAtUtc)
                .FirstOrDefaultAsync();

            if (firstMsg != null)
            {
                firstMsg.Body = request.Message;
                await _repository.communicationMessages.ReplaceOneAsync(x => x.Id == firstMsg.Id, firstMsg);
            }

            TraceAudit(thread.Id.ToString(), thread.TargetReference, adminLogin, "AGENT", "COMMUNICATION_UPDATED");

            return await GetThreadAsync(thread.Id.ToString(), adminLogin, true);
        }

        public async Task<CommunicationThreadDto> GetThreadAsync(string id, string callerLogin, bool isAdmin)
        {
            if (!ObjectId.TryParse(id, out ObjectId threadId))
            {
                throw new ArgumentException("Identifiant de communication invalide.");
            }

            var thread = await _repository.communicationThreads.Find(x => x.Id == threadId).FirstOrDefaultAsync();
            if (thread == null)
            {
                throw new KeyNotFoundException("Fil de communication introuvable.");
            }

            if (isAdmin)
            {
                ValidateAdmin(callerLogin, out _);
            }
            else
            {
                if (thread.CitizenLogin != callerLogin)
                {
                    throw new UnauthorizedAccessException("Vous n'êtes pas autorisé à accéder à cette communication.");
                }
            }

            if (!isAdmin)
            {
                await MarkMessagesAsReadForCitizenAsync(id, callerLogin);
            }

            var citizen = _repository.utilisateurs.Find(u => u.Login == thread.CitizenLogin).FirstOrDefault();
            string citizenDisplayName = citizen != null ? citizen.Name : thread.CitizenLogin;

            var messages = await _repository.communicationMessages.Find(x => x.ThreadId == threadId)
                .SortBy(x => x.CreatedAtUtc)
                .ToListAsync();

            var messagesDtos = messages.Select(m => new CommunicationMessageDto
            {
                Id = m.Id.ToString(),
                ThreadId = m.ThreadId.ToString(),
                SenderType = m.SenderType,
                SenderLogin = m.SenderLogin,
                SenderDisplayName = m.SenderDisplayName,
                Body = m.Body,
                CreatedAtUtc = m.CreatedAtUtc,
                Attachments = m.Attachments?.Select(a => new CommunicationAttachmentDto
                {
                    Id = a.Id,
                    FileName = a.FileName,
                    MimeType = a.MimeType,
                    Size = a.Size,
                    CreatedAtUtc = a.CreatedAtUtc
                }).ToList() ?? new List<CommunicationAttachmentDto>(),
                IsEdited = m.IsEdited,
                EditedAtUtc = m.EditedAtUtc,
                EditedBy = m.EditedBy,
                IsReadByCitizen = m.IsReadByCitizen,
                ReadByCitizenAtUtc = m.ReadByCitizenAtUtc
            }).ToList();

            var dto = new CommunicationThreadDto
            {
                Id = thread.Id.ToString(),
                Type = thread.Type.ToString(),
                Subject = thread.Subject,
                TargetType = thread.TargetType,
                TargetId = thread.TargetId,
                TargetReference = thread.TargetReference,
                CitizenLogin = thread.CitizenLogin,
                CitizenDisplayName = citizenDisplayName,
                Status = thread.Status.ToString(),
                CreatedByLogin = thread.CreatedBy?.Login,
                CreatedByDisplayName = thread.CreatedBy?.DisplayName,
                CreatedAtUtc = thread.CreatedAtUtc,
                UpdatedAtUtc = thread.UpdatedAtUtc,
                ReadAtUtc = thread.ReadAtUtc,
                ClosedAtUtc = thread.ClosedAtUtc,
                ClosedByLogin = thread.ClosedBy,
                Messages = messagesDtos
            };

            if (thread.PaymentContext != null)
            {
                dto.PaymentContext = new PaymentContextDto
                {
                    DemandeId = thread.PaymentContext.DemandeId,
                    QuoteId = thread.PaymentContext.QuoteId,
                    PaymentState = thread.PaymentContext.PaymentState
                };
            }

            if (!isAdmin)
            {
                if (thread.Status == CommunicationStatus.SENT && !thread.ReadAtUtc.HasValue)
                {
                    thread.Status = CommunicationStatus.READ;
                    thread.ReadAtUtc = DateTime.UtcNow;
                    thread.UpdatedAtUtc = DateTime.UtcNow;
                    await _repository.communicationThreads.ReplaceOneAsync(x => x.Id == thread.Id, thread);

                    dto.Status = "READ";
                    dto.ReadAtUtc = thread.ReadAtUtc;

                    TraceAudit(thread.Id.ToString(), thread.TargetReference, callerLogin, "CITIZEN", "COMMUNICATION_READ");
                }
            }

            return dto;
        }

        public async Task<CommunicationThreadDto> CloseAsync(string id, string adminLogin)
        {
            ValidateAdmin(adminLogin, out _);

            if (!ObjectId.TryParse(id, out ObjectId threadId))
            {
                throw new ArgumentException("Identifiant de communication invalide.");
            }

            var thread = await _repository.communicationThreads.Find(x => x.Id == threadId).FirstOrDefaultAsync();
            if (thread == null)
            {
                throw new KeyNotFoundException("Fil de communication introuvable.");
            }

            if (thread.Status == CommunicationStatus.CLOSED)
            {
                throw new InvalidOperationException("Cette communication est déjà clôturée.");
            }

            thread.Status = CommunicationStatus.CLOSED;
            thread.ClosedAtUtc = DateTime.UtcNow;
            thread.ClosedBy = adminLogin;
            thread.UpdatedAtUtc = DateTime.UtcNow;

            await _repository.communicationThreads.ReplaceOneAsync(x => x.Id == thread.Id, thread);

            TraceAudit(thread.Id.ToString(), thread.TargetReference, adminLogin, "AGENT", "COMMUNICATION_CLOSED");

            return await GetThreadAsync(thread.Id.ToString(), adminLogin, true);
        }

        public async Task<CommunicationMessageDto> ReplyByAdminAsync(string id, string messageBody, string adminLogin)
        {
            ValidateAdmin(adminLogin, out var admin);

            if (string.IsNullOrEmpty(messageBody))
            {
                throw new ArgumentException("Le contenu du message est obligatoire.");
            }

            if (!ObjectId.TryParse(id, out ObjectId threadId))
            {
                throw new ArgumentException("Identifiant de communication invalide.");
            }

            var thread = await _repository.communicationThreads.Find(x => x.Id == threadId).FirstOrDefaultAsync();
            if (thread == null)
            {
                throw new KeyNotFoundException("Fil de communication introuvable.");
            }

            if (thread.Status == CommunicationStatus.CLOSED)
            {
                throw new InvalidOperationException("Impossible de répondre sur un fil de discussion clôturé.");
            }

            var message = new CommunicationMessage
            {
                ThreadId = thread.Id,
                SenderType = "AGENT",
                SenderLogin = admin.Login,
                SenderDisplayName = admin.UserName,
                Body = messageBody,
                CreatedAtUtc = DateTime.UtcNow,
                Attachments = new List<CommunicationAttachment>(),
                IsReadByCitizen = false,
                ReadByCitizenAtUtc = null
            };

            await _repository.communicationMessages.InsertOneAsync(message);

            // Set thread state back to SENT (Admin waiting for Citizen reply)
            thread.Status = CommunicationStatus.SENT;
            thread.UpdatedAtUtc = DateTime.UtcNow;
            await _repository.communicationThreads.ReplaceOneAsync(x => x.Id == thread.Id, thread);

            // Trigger portal notification bridge to alert citizen
            var existingNotif = await _repository.notifications
                .Find(n => n.Usr == thread.CitizenLogin && n.ActionTargetId == thread.Id.ToString() && !n.IsRead)
                .FirstOrDefaultAsync();

            if (existingNotif != null)
            {
                existingNotif.Date = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm");
                existingNotif.CreatedAt = DateTime.UtcNow;
                existingNotif.MessageFr = $"Une nouvelle réponse concernant votre demande {thread.TargetReference} est disponible.";
                existingNotif.MessageAr = $"يوجد رد جديد بخصوص طلبكم رقم {thread.TargetReference}.";
                existingNotif.Message = existingNotif.MessageFr;
                await _repository.notifications.ReplaceOneAsync(n => n.Id == existingNotif.Id, existingNotif);
            }
            else
            {
                var notification = new Notification
                {
                    Usr = thread.CitizenLogin,
                    SourceType = "PORTAIL",
                    EventType = "COMMUNICATION_RECEIVED",
                    ActionType = "OPEN_COMMUNICATION",
                    ActionTargetId = thread.Id.ToString(),
                    DemandeId = thread.TargetId,
                    NumeroDemande = thread.TargetReference,
                    TitleFr = "Nouveau message de l'ONAS",
                    TitleAr = "رسالة جديدة من الديوان الوطني للتطهير",
                    MessageFr = $"Une nouvelle réponse concernant votre demande {thread.TargetReference} est disponible.",
                    MessageAr = $"يوجد رد جديد بخصوص طلبكم رقم {thread.TargetReference}.",
                    Message = $"Une nouvelle réponse concernant votre demande {thread.TargetReference} est disponible.",
                    Date = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm"),
                    CreatedAt = DateTime.UtcNow,
                    IsRead = false,
                    ReadAt = null
                };
                await _repository.notifications.InsertOneAsync(notification);
            }

            // Email Bridge
            var citizenUser = _repository.utilisateurs.Find(u => u.Login == thread.CitizenLogin).FirstOrDefault();
            if (citizenUser != null && !string.IsNullOrEmpty(citizenUser.Mail))
            {
                try
                {
                    SendMailAlert(
                        citizenUser.Mail,
                        "ONAS - Nouveau message",
                        $"Bonjour,<br/><br/>Une nouvelle réponse concernant votre dossier {thread.TargetReference} a été envoyée par l'ONAS.<br/>Veuillez vous connecter à votre portail citoyen pour le consulter."
                    );
                }
                catch (Exception)
                {
                    // Failures in SMTP should not block execution
                }
            }

            // Audit
            TraceAudit(thread.Id.ToString(), thread.TargetReference, admin.Login, "AGENT", "COMMUNICATION_AGENT_REPLIED");

            return new CommunicationMessageDto
            {
                Id = message.Id.ToString(),
                ThreadId = message.ThreadId.ToString(),
                SenderType = message.SenderType,
                SenderLogin = message.SenderLogin,
                SenderDisplayName = message.SenderDisplayName,
                Body = message.Body,
                CreatedAtUtc = message.CreatedAtUtc,
                Attachments = new List<CommunicationAttachmentDto>(),
                IsReadByCitizen = message.IsReadByCitizen,
                ReadByCitizenAtUtc = message.ReadByCitizenAtUtc
            };
        }

        public async Task<CommunicationMessageDto> ReplyByCitizenAsync(string id, string messageBody, List<AttachmentUploadInput> attachments, string citizenLogin)
        {
            if (!ObjectId.TryParse(id, out ObjectId threadId))
            {
                throw new ArgumentException("Identifiant de communication invalide.");
            }

            var thread = await _repository.communicationThreads.Find(x => x.Id == threadId).FirstOrDefaultAsync();
            if (thread == null)
            {
                throw new KeyNotFoundException("Fil de communication introuvable.");
            }

            if (thread.CitizenLogin != citizenLogin)
            {
                throw new UnauthorizedAccessException("Vous n'êtes pas autorisé à accéder à cette communication.");
            }

            if (thread.Status == CommunicationStatus.CLOSED)
            {
                throw new InvalidOperationException("Impossible de répondre sur un fil de discussion clôturé.");
            }

            var citizen = _repository.utilisateurs.Find(u => u.Login == citizenLogin).FirstOrDefault();
            string citizenDisplayName = citizen != null ? citizen.Name : citizenLogin;

            var attachmentList = new List<CommunicationAttachment>();

            if (attachments != null && attachments.Count > 0)
            {
                if (thread.Type != CommunicationType.ATTACHMENT)
                {
                    throw new InvalidOperationException("Le dépôt de fichiers n'est pas autorisé sur ce type de communication.");
                }

                foreach (var att in attachments)
                {
                    if (att.Size == 0) throw new ArgumentException("Un fichier est vide.");
                    if (att.Size > 5 * 1024 * 1024) throw new ArgumentException("La taille d'un fichier dépasse la limite autorisée (5 Mo).");

                    var extension = Path.GetExtension(att.FileName).ToLowerInvariant();
                    var allowedExtensions = new[] { ".pdf", ".png", ".jpg", ".jpeg" };
                    if (!allowedExtensions.Contains(extension))
                    {
                        throw new ArgumentException("Extension de fichier non autorisée. Seuls les fichiers PDF, PNG, JPG, JPEG sont acceptés.");
                    }

                    var allowedMimeTypes = new[] { "application/pdf", "image/png", "image/jpeg", "image/jpg", "image/pjpeg" };
                    if (!allowedMimeTypes.Contains(att.MimeType.ToLowerInvariant()))
                    {
                        throw new ArgumentException("Type MIME du fichier non autorisé.");
                    }

                    if (att.FileName.Contains("..") || att.FileName.Contains("/") || att.FileName.Contains("\\"))
                    {
                        throw new ArgumentException("Nom de fichier invalide.");
                    }

                    // Save Physical file
                    var uploadRootPath = _settings?.Value?.UploadRootPath;
                    if (string.IsNullOrWhiteSpace(uploadRootPath))
                    {
                        throw new InvalidOperationException("UploadRootPath configuration is missing.");
                    }

                    var uploadDir = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "COMMUNICATIONS", thread.Id.ToString());
                    if (!Directory.Exists(uploadDir))
                    {
                        Directory.CreateDirectory(uploadDir);
                    }

                    var storedFileName = $"{Guid.NewGuid()}{extension}";
                    var physicalPath = Path.Combine(uploadDir, storedFileName);

                    using (var fileDest = File.Create(physicalPath))
                    {
                        att.Stream.CopyTo(fileDest);
                    }

                    attachmentList.Add(new CommunicationAttachment
                    {
                        Id = Guid.NewGuid().ToString("N"),
                        FileName = att.FileName,
                        StoredFileName = storedFileName,
                        MimeType = att.MimeType,
                        Size = att.Size,
                        CreatedAtUtc = DateTime.UtcNow
                    });
                }
            }

            var message = new CommunicationMessage
            {
                ThreadId = thread.Id,
                SenderType = "CITIZEN",
                SenderLogin = citizenLogin,
                SenderDisplayName = citizenDisplayName,
                Body = messageBody,
                CreatedAtUtc = DateTime.UtcNow,
                Attachments = attachmentList,
                IsReadByCitizen = true,
                ReadByCitizenAtUtc = DateTime.UtcNow
            };

            await _repository.communicationMessages.InsertOneAsync(message);

            // Update thread state to RESPONDED
            thread.Status = CommunicationStatus.RESPONDED;
            thread.UpdatedAtUtc = DateTime.UtcNow;
            await _repository.communicationThreads.ReplaceOneAsync(x => x.Id == thread.Id, thread);

            // Audit
            TraceAudit(thread.Id.ToString(), thread.TargetReference, citizenLogin, "CITIZEN", "COMMUNICATION_CITIZEN_REPLIED");

            return new CommunicationMessageDto
            {
                Id = message.Id.ToString(),
                ThreadId = message.ThreadId.ToString(),
                SenderType = message.SenderType,
                SenderLogin = message.SenderLogin,
                SenderDisplayName = message.SenderDisplayName,
                Body = message.Body,
                CreatedAtUtc = message.CreatedAtUtc,
                Attachments = message.Attachments.Select(a => new CommunicationAttachmentDto
                {
                    Id = a.Id,
                    FileName = a.FileName,
                    MimeType = a.MimeType,
                    Size = a.Size,
                    CreatedAtUtc = a.CreatedAtUtc
                }).ToList(),
                IsReadByCitizen = message.IsReadByCitizen,
                ReadByCitizenAtUtc = message.ReadByCitizenAtUtc
            };
        }

        public async Task<(Stream Stream, string MimeType, string FileName)> GetAttachmentAsync(string threadId, string attachmentId, string callerLogin, bool isAdmin)
        {
            if (!ObjectId.TryParse(threadId, out ObjectId threadObjectId))
            {
                throw new ArgumentException("Identifiant de fil invalide.");
            }

            var thread = await _repository.communicationThreads.Find(x => x.Id == threadObjectId).FirstOrDefaultAsync();
            if (thread == null)
            {
                throw new KeyNotFoundException("Fil de communication introuvable.");
            }

            if (isAdmin)
            {
                ValidateAdmin(callerLogin, out _);
            }
            else
            {
                if (thread.CitizenLogin != callerLogin)
                {
                    throw new UnauthorizedAccessException("Accès non autorisé.");
                }
            }

            // Find message containing this attachment
            var filter = Builders<CommunicationMessage>.Filter.And(
                Builders<CommunicationMessage>.Filter.Eq(x => x.ThreadId, threadObjectId),
                Builders<CommunicationMessage>.Filter.ElemMatch(x => x.Attachments, a => a.Id == attachmentId)
            );

            var message = await _repository.communicationMessages.Find(filter).FirstOrDefaultAsync();
            if (message == null)
            {
                throw new KeyNotFoundException("Pièce jointe introuvable.");
            }

            var attachment = message.Attachments.FirstOrDefault(a => a.Id == attachmentId);
            if (attachment == null)
            {
                throw new KeyNotFoundException("Pièce jointe introuvable.");
            }

            // Resolve path
            var uploadRootPath = _settings?.Value?.UploadRootPath;
            if (string.IsNullOrWhiteSpace(uploadRootPath))
            {
                throw new InvalidOperationException("UploadRootPath configuration is missing.");
            }

            var physicalPath = Path.Combine(uploadRootPath, "ONAS_PORTAIL", "COMMUNICATIONS", threadId, attachment.StoredFileName);
            if (!File.Exists(physicalPath))
            {
                throw new FileNotFoundException("Le fichier physique est introuvable.");
            }

            var stream = File.OpenRead(physicalPath);
            return (stream, attachment.MimeType, attachment.FileName);
        }

        private bool SendMailAlert(string toEmail, string subject, string body)
        {
            try
            {
                var host = _repository.GetType().Assembly != null ? "localhost" : "localhost"; // Safe default
                // Load SMTP from configuration file
                var emailConfig = new ConfigurationBuilder()
                    .SetBasePath(Environment.CurrentDirectory)
                    .AddJsonFile("appsettings.json", optional: true)
                    .Build();

                var hostSmtp = emailConfig["Email:Host"];
                var portStr = emailConfig["Email:Port"];
                var user = emailConfig["Email:User"];
                var password = emailConfig["Email:Password"];
                var emailFrom = emailConfig["Email:Email"];
                var enableSsl = !string.IsNullOrEmpty(emailConfig["Email:WithSSL"]);

                if (string.IsNullOrEmpty(hostSmtp) || string.IsNullOrEmpty(emailFrom) || string.IsNullOrEmpty(toEmail))
                {
                    return false;
                }

                using (var client = new SmtpClient(hostSmtp, int.Parse(portStr)))
                {
                    if (!string.IsNullOrEmpty(user))
                    {
                        client.Credentials = new NetworkCredential(user, password);
                    }
                    client.EnableSsl = enableSsl;

                    using (var mailMessage = new MailMessage())
                    {
                        mailMessage.To.Add(new MailAddress(toEmail));
                        mailMessage.From = new MailAddress(emailFrom);
                        mailMessage.Subject = subject;
                        mailMessage.IsBodyHtml = true;
                        mailMessage.Body = body;

                        client.Send(mailMessage);
                    }
                }
                return true;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"[SMTP Error] Failed to send email alert: {ex.Message}");
                return false;
            }
        }

        public async Task<CommunicationMessageDto> EditMessageAsync(string threadId, string messageId, string newContent, string adminLogin)
        {
            ValidateAdmin(adminLogin, out var admin);

            if (string.IsNullOrWhiteSpace(newContent))
            {
                throw new ArgumentException("Le contenu du message ne peut pas être vide.");
            }

            if (!ObjectId.TryParse(threadId, out ObjectId tId))
            {
                throw new ArgumentException("Identifiant de discussion invalide.");
            }

            if (!ObjectId.TryParse(messageId, out ObjectId mId))
            {
                throw new ArgumentException("Identifiant de message invalide.");
            }

            var thread = await _repository.communicationThreads.Find(x => x.Id == tId).FirstOrDefaultAsync();
            if (thread == null)
            {
                throw new KeyNotFoundException("Fil de discussion introuvable.");
            }

            if (thread.Status == CommunicationStatus.CLOSED)
            {
                throw new InvalidOperationException("Modification interdite : la conversation est clôturée.");
            }

            var message = await _repository.communicationMessages.Find(x => x.Id == mId).FirstOrDefaultAsync();
            if (message == null)
            {
                throw new KeyNotFoundException("Message introuvable.");
            }

            if (message.ThreadId != tId)
            {
                throw new InvalidOperationException("Le message n'appartient pas à cette conversation.");
            }

            if (message.SenderType != "AGENT")
            {
                throw new UnauthorizedAccessException("Vous ne pouvez pas modifier un message envoyé par un citoyen.");
            }

            if (message.SenderLogin != admin.Login)
            {
                throw new UnauthorizedAccessException("Vous ne pouvez modifier que les messages que vous avez vous-même rédigés.");
            }

            // Save history
            if (message.EditHistory == null)
            {
                message.EditHistory = new List<CommunicationMessageEditHistory>();
            }

            message.EditHistory.Add(new CommunicationMessageEditHistory
            {
                OldContent = message.Body,
                NewContent = newContent,
                EditedBy = admin.Login,
                EditedAtUtc = DateTime.UtcNow
            });

            // Update message
            message.Body = newContent;
            message.IsEdited = true;
            message.EditedAtUtc = DateTime.UtcNow;
            message.EditedBy = admin.Login;

            await _repository.communicationMessages.ReplaceOneAsync(x => x.Id == message.Id, message);

            // Audit
            TraceAudit(thread.Id.ToString(), thread.TargetReference, admin.Login, "AGENT", "COMMUNICATION_MESSAGE_EDITED");

            return new CommunicationMessageDto
            {
                Id = message.Id.ToString(),
                ThreadId = message.ThreadId.ToString(),
                SenderType = message.SenderType,
                SenderLogin = message.SenderLogin,
                SenderDisplayName = message.SenderDisplayName,
                Body = message.Body,
                CreatedAtUtc = message.CreatedAtUtc,
                Attachments = message.Attachments?.Select(a => new CommunicationAttachmentDto
                {
                    Id = a.Id,
                    FileName = a.FileName,
                    MimeType = a.MimeType,
                    Size = a.Size,
                    CreatedAtUtc = a.CreatedAtUtc
                }).ToList() ?? new List<CommunicationAttachmentDto>(),
                IsEdited = message.IsEdited,
                EditedAtUtc = message.EditedAtUtc,
                EditedBy = message.EditedBy,
                IsReadByCitizen = message.IsReadByCitizen,
                ReadByCitizenAtUtc = message.ReadByCitizenAtUtc
            };
        }

        public async Task<int> GetUnreadCountForCitizenAsync(string citizenLogin)
        {
            var threads = await _repository.communicationThreads.Find(t => 
                t.CitizenLogin == citizenLogin || 
                t.CitizenLogin == citizenLogin.ToLower() || 
                t.CitizenLogin == citizenLogin.ToUpper()).ToListAsync();
            
            if (threads == null || !threads.Any())
            {
                return 0;
            }

            var threadIds = threads.Select(t => t.Id).ToList();

            var unreadMessagesCount = await _repository.communicationMessages.CountDocumentsAsync(m => 
                threadIds.Contains(m.ThreadId) && 
                m.SenderType != "CITIZEN" && 
                m.IsReadByCitizen == false);

            return (int)unreadMessagesCount;
        }

        public async Task MarkMessagesAsReadForCitizenAsync(string threadId, string citizenLogin)
        {
            if (!ObjectId.TryParse(threadId, out ObjectId threadObjectId))
            {
                return;
            }

            var thread = await _repository.communicationThreads.Find(t => t.Id == threadObjectId).FirstOrDefaultAsync();
            if (thread == null || 
                (!thread.CitizenLogin.Equals(citizenLogin, StringComparison.OrdinalIgnoreCase)))
            {
                return;
            }

            var filter = Builders<CommunicationMessage>.Filter.And(
                Builders<CommunicationMessage>.Filter.Eq(m => m.ThreadId, threadObjectId),
                Builders<CommunicationMessage>.Filter.Ne(m => m.SenderType, "CITIZEN"),
                Builders<CommunicationMessage>.Filter.Eq(m => m.IsReadByCitizen, false)
            );

            var update = Builders<CommunicationMessage>.Update
                .Set(m => m.IsReadByCitizen, true)
                .Set(m => m.ReadByCitizenAtUtc, DateTime.UtcNow);

            await _repository.communicationMessages.UpdateManyAsync(filter, update);

            // Also mark corresponding portal notifications as read
            if (_repository.notifications != null)
            {
                var notifFilter = Builders<Notification>.Filter.And(
                    Builders<Notification>.Filter.Eq(n => n.Usr, citizenLogin),
                    Builders<Notification>.Filter.Eq(n => n.ActionTargetId, threadId),
                    Builders<Notification>.Filter.Eq(n => n.IsRead, false)
                );

                var notifUpdate = Builders<Notification>.Update
                    .Set(n => n.IsRead, true)
                    .Set(n => n.ReadAt, DateTime.UtcNow);

                await _repository.notifications.UpdateManyAsync(notifFilter, notifUpdate);
            }
        }

        public async Task<List<MessageCenterItemDto>> GetMessageCenterItemsAsync(string citizenLogin)
        {
            var threads = await _repository.communicationThreads.Find(t => 
                t.CitizenLogin == citizenLogin || 
                t.CitizenLogin == citizenLogin.ToLower() || 
                t.CitizenLogin == citizenLogin.ToUpper()).ToListAsync();

            var items = new List<MessageCenterItemDto>();

            if (threads == null || !threads.Any())
            {
                return items;
            }

            foreach (var thread in threads)
            {
                var messages = await _repository.communicationMessages.Find(m => m.ThreadId == thread.Id).ToListAsync();
                if (messages == null || !messages.Any())
                {
                    continue;
                }

                var latestMessage = messages.OrderByDescending(m => m.CreatedAtUtc).FirstOrDefault();
                var unreadCount = messages.Count(m => m.SenderType != "CITIZEN" && m.IsReadByCitizen == false);

                items.Add(new MessageCenterItemDto
                {
                    ThreadId = thread.Id.ToString(),
                    TargetReference = thread.TargetReference,
                    Subject = thread.Subject,
                    LatestMessagePreview = latestMessage?.Body ?? "",
                    LatestMessageAtUtc = latestMessage?.CreatedAtUtc ?? thread.UpdatedAtUtc,
                    LatestMessageSender = latestMessage?.SenderType ?? "AGENT",
                    UnreadCount = unreadCount
                });
            }

            return items.OrderByDescending(i => i.LatestMessageAtUtc).ToList();
        }

        private void TraceAudit(string threadId, string targetRef, string actorLogin, string actorType, string eventName)
        {
            try
            {
                var trace = new AdminTrace
                {
                    Admin = actorLogin,
                    IdAction = eventName,
                    LibelleAction = eventName,
                    Domaine = "COMMUNICATION",
                    Message = $"ThreadId: {threadId}, TargetRef: {targetRef}, ActorType: {actorType}",
                    DateAction = DateTime.UtcNow.ToString("dd/MM/yyyy HH:mm:ss")
                };
                _repository.adminTraces.InsertOne(trace);
            }
            catch (Exception ex)
            {
                System.Diagnostics.Trace.WriteLine($"[Audit Error] Failed to insert trace: {ex.Message}");
            }
        }
    }
}
