using DiscussionBoard.Models;

namespace DiscussionBoard.Services
{
    public interface IPrivateMessageService
    {
        Task<List<PrivateMessage>> GetInboxAsync(string userId);

        Task<List<PrivateMessage>> GetSentAsync(string userId);

        Task<PrivateMessage?> GetMessageForUserAsync(int messageId, string userId);

        Task<(bool Success, string? ErrorMessage, PrivateMessage? Message)> SendMessageAsync(
            string senderId,
            string recipientIdentifier,
            string subject,
            string body);

        Task<int> GetUnreadCountAsync(string userId);
    }
}

