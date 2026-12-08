using System.Security.Claims;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Messages
{
    [Authorize]
    public class DetailsModel : PageModel
    {
        private readonly IPrivateMessageService _messageService;

        /// <summary>Initializes a new instance of <see cref="DetailsModel"/>.</summary>
        public DetailsModel(IPrivateMessageService messageService) => _messageService = messageService;

        /// <summary>Gets or sets the retrieved private message.</summary>
        public PrivateMessage Message { get; set; } = default!;

        /// <summary>Loads the message if authorized, returning NotFound otherwise.</summary>
        public async Task<IActionResult> OnGetAsync(int id)
        {
            var userId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var message = await _messageService.GetMessageForUserAsync(id, userId);

            if (message == null)
            {
                return NotFound();
            }

            Message = message;
            return Page();
        }
    }
}
