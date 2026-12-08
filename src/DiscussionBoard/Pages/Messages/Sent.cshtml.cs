using System.Security.Claims;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Messages
{
    [Authorize]
    public class SentModel : PageModel
    {
        private readonly IPrivateMessageService _messageService;

        /// <summary>Initializes a new instance of <see cref="SentModel"/>.</summary>
        public SentModel(IPrivateMessageService messageService) => _messageService = messageService;

        /// <summary>Gets or sets the sent messages.</summary>
        public List<PrivateMessage> Messages { get; set; } = new();

        /// <summary>Loads sent messages for the current user.</summary>
        public async Task OnGetAsync()
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            Messages = await _messageService.GetSentAsync(userId);
        }
    }
}
