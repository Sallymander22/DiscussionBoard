using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services
{
    public class PrivateMessageService : IPrivateMessageService
    {
        private readonly ApplicationDbContext _context;
        private readonly ILogger<PrivateMessageService> _logger;

        public PrivateMessageService(ApplicationDbContext context, ILogger<PrivateMessageService> logger)
        {
            _context = context;
            _logger = logger;
        }

        public async Task<List<PrivateMessage>> GetInboxAsync(string userId)
        {
            return await _context.PrivateMessages
                .AsNoTracking()
                .Include(m => m.Sender)
                .Where(m => m.RecipientId == userId && !m.IsDeleted)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();
        }

        public async Task<List<PrivateMessage>> GetSentAsync(string userId)
        {
            return await _context.PrivateMessages
                .AsNoTracking()
                .Include(m => m.Recipient)
                .Where(m => m.SenderId == userId && !m.IsDeleted)
                .OrderByDescending(m => m.SentAt)
                .ToListAsync();
        }

        public async Task<PrivateMessage?> GetMessageForUserAsync(int messageId, string userId)
        {
            var message = await _context.PrivateMessages
                .Include(m => m.Sender)
                .Include(m => m.Recipient)
                .FirstOrDefaultAsync(m => m.Id == messageId && !m.IsDeleted);

            if (message == null)
            {
                return null;
            }

            if (message.SenderId != userId && message.RecipientId != userId)
            {
                _logger.LogWarning("Unauthorized private message access attempt by user {UserId} for message {MessageId}.", userId, messageId);
                return null;
            }

            if (message.RecipientId == userId && !message.IsRead)
            {
                message.IsRead = true;
                await _context.SaveChangesAsync();
                _logger.LogInformation("Private message {MessageId} marked as read by recipient {UserId}.", messageId, userId);
            }

            return message;
        }

        public async Task<(bool Success, string? ErrorMessage, PrivateMessage? Message)> SendMessageAsync(
            string senderId,
            string recipientIdentifier,
            string subject,
            string body)
        {
            var trimmedRecipient = recipientIdentifier?.Trim() ?? string.Empty;
            var trimmedSubject = subject?.Trim() ?? string.Empty;
            var trimmedBody = body?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(trimmedRecipient))
            {
                return (false, "Recipient username or email is required.", null);
            }

            if (string.IsNullOrWhiteSpace(trimmedSubject) || trimmedSubject.Length > 150)
            {
                return (false, "Subject must be between 1 and 150 characters.", null);
            }

            if (string.IsNullOrWhiteSpace(trimmedBody) || trimmedBody.Length > 4000)
            {
                return (false, "Message body must be between 1 and 4000 characters.", null);
            }

            var normalized = trimmedRecipient.ToUpperInvariant();
            var recipient = await _context.Users
                .FirstOrDefaultAsync(u => u.NormalizedUserName == normalized || u.NormalizedEmail == normalized);

            if (recipient == null)
            {
                _logger.LogWarning("User {SenderId} attempted to message unknown recipient.", senderId);
                return (false, "Recipient user was not found.", null);
            }

            if (recipient.Id == senderId)
            {
                return (false, "You cannot send a private message to yourself.", null);
            }

            var message = new PrivateMessage
            {
                SenderId = senderId,
                RecipientId = recipient.Id,
                Subject = trimmedSubject,
                Body = trimmedBody,
                SentAt = DateTime.UtcNow,
                IsRead = false
            };

            _context.PrivateMessages.Add(message);
            await _context.SaveChangesAsync();

            _logger.LogInformation("Private message {MessageId} sent from {SenderId} to {RecipientId}.", message.Id, senderId, recipient.Id);
            return (true, null, message);
        }

        public async Task<int> GetUnreadCountAsync(string userId)
        {
            return await _context.PrivateMessages
                .CountAsync(m => m.RecipientId == userId && !m.IsRead && !m.IsDeleted);
        }
    }
}

