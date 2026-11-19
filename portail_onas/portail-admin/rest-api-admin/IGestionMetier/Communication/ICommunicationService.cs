using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;

namespace IGestionMetier.Communication
{
    public class SearchCommunicationRequest
    {
        public string Subject { get; set; }
        public string Citizen { get; set; }
        public string Reference { get; set; }
        public string Type { get; set; }
        public string Status { get; set; }
        public DateTime? DateFrom { get; set; }
        public DateTime? DateTo { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class CreateCommunicationRequest
    {
        public string Type { get; set; } // TEXT | ATTACHMENT | PAYMENT
        public string TargetType { get; set; } // BRANCHEMENT | CONTRACT | RECLAMATION | IDENTITY
        public string TargetId { get; set; }
        public string TargetReference { get; set; }
        public string Subject { get; set; }
        public string Message { get; set; }
        public string QuoteId { get; set; } // Required if type is PAYMENT
    }

    public class UpdateCommunicationRequest
    {
        public string Subject { get; set; }
        public string Message { get; set; }
    }

    public class CommunicationAttachmentDto
    {
        public string Id { get; set; }
        public string FileName { get; set; }
        public string MimeType { get; set; }
        public long Size { get; set; }
        public DateTime CreatedAtUtc { get; set; }
    }

    public class CommunicationMessageDto
    {
        public string Id { get; set; }
        public string ThreadId { get; set; }
        public string SenderType { get; set; } // AGENT | CITIZEN
        public string SenderLogin { get; set; }
        public string SenderDisplayName { get; set; }
        public string Body { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public List<CommunicationAttachmentDto> Attachments { get; set; } = new List<CommunicationAttachmentDto>();
        public bool IsEdited { get; set; }
        public DateTime? EditedAtUtc { get; set; }
        public string EditedBy { get; set; }
        public bool? IsReadByCitizen { get; set; }
        public DateTime? ReadByCitizenAtUtc { get; set; }
    }

    public class PaymentContextDto
    {
        public string DemandeId { get; set; }
        public string QuoteId { get; set; }
        public string PaymentState { get; set; }
    }

    public class CommunicationThreadDto
    {
        public string Id { get; set; }
        public string Type { get; set; }
        public string Subject { get; set; }
        public string TargetType { get; set; }
        public string TargetId { get; set; }
        public string TargetReference { get; set; }
        public string CitizenLogin { get; set; }
        public string CitizenDisplayName { get; set; }
        public string Status { get; set; }
        public string CreatedByLogin { get; set; }
        public string CreatedByDisplayName { get; set; }
        public DateTime CreatedAtUtc { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public DateTime? ReadAtUtc { get; set; }
        public DateTime? ClosedAtUtc { get; set; }
        public string ClosedByLogin { get; set; }
        public PaymentContextDto PaymentContext { get; set; }
        public List<CommunicationMessageDto> Messages { get; set; } = new List<CommunicationMessageDto>();
    }

    public class CommunicationListItemDto
    {
        public string Id { get; set; }
        public string Subject { get; set; }
        public string CitizenLogin { get; set; }
        public string CitizenDisplayName { get; set; }
        public string TargetReference { get; set; }
        public string Type { get; set; }
        public string Status { get; set; }
        public DateTime UpdatedAtUtc { get; set; }
        public string LastMessageBody { get; set; }
    }

    public class MessageCenterItemDto
    {
        public string ThreadId { get; set; }
        public string TargetReference { get; set; }
        public string Subject { get; set; }
        public string LatestMessagePreview { get; set; }
        public DateTime LatestMessageAtUtc { get; set; }
        public string LatestMessageSender { get; set; }
        public int UnreadCount { get; set; }
    }

    public class PagedResultDto<T>
    {
        public List<T> Items { get; set; } = new List<T>();
        public long Total { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
    }

    public class AttachmentUploadInput
    {
        public string FileName { get; set; }
        public string MimeType { get; set; }
        public long Size { get; set; }
        public Stream Stream { get; set; }
    }

    public interface ICommunicationService
    {
        Task<PagedResultDto<CommunicationListItemDto>> SearchAsync(SearchCommunicationRequest request, string adminLogin);
        Task<CommunicationThreadDto> CreateAsync(CreateCommunicationRequest request, string adminLogin);
        Task<CommunicationThreadDto> UpdateAsync(string id, UpdateCommunicationRequest request, string adminLogin);
        Task<CommunicationThreadDto> GetThreadAsync(string id, string callerLogin, bool isAdmin);
        Task<CommunicationThreadDto> CloseAsync(string id, string adminLogin);
        Task<CommunicationMessageDto> ReplyByAdminAsync(string id, string messageBody, string adminLogin);
        Task<CommunicationMessageDto> ReplyByCitizenAsync(string id, string messageBody, List<AttachmentUploadInput> attachments, string citizenLogin);
        Task<(Stream Stream, string MimeType, string FileName)> GetAttachmentAsync(string threadId, string attachmentId, string callerLogin, bool isAdmin);
        Task<CommunicationMessageDto> EditMessageAsync(string threadId, string messageId, string newContent, string adminLogin);
        Task<int> GetUnreadCountForCitizenAsync(string citizenLogin);
        Task MarkMessagesAsReadForCitizenAsync(string threadId, string citizenLogin);
        Task<List<MessageCenterItemDto>> GetMessageCenterItemsAsync(string citizenLogin);
    }
}
