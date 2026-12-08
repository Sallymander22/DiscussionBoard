using System.Security.Claims;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Messages
{
    [Authorize]
    public class IndexModel : PageModel
    {
        private readonly IPrivateMessageService _messageService;

        /// <summary>Initializes a new instance of <see cref="IndexModel"/>.</summary>
        public IndexModel(IPrivateMessageService messageService) => _messageService = messageService;

        /// <summary>Gets or sets the received messages.</summary>
        public List<PrivateMessage> Messages { get; set; } = new();

        /// <summary>Loads inbox messages for the current user.</summary>
        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            Messages = await _messageService.GetInboxAsync(userId);
        }
    }
}
