using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace DiscussionBoard.Pages.Messages
{
    [Authorize]
    public class CreateModel : PageModel
    {
        private readonly IPrivateMessageService _messageService;

        /// <summary>Initializes a new instance of <see cref="CreateModel"/>.</summary>
        public CreateModel(IPrivateMessageService messageService) => _messageService = messageService;

        /// <summary>Gets or sets the recipient username or email.</summary>
        [BindProperty, Required, Display(Name = "Recipient (Username or Email)")]
        public string Recipient { get; set; } = string.Empty;

        /// <summary>Gets or sets the message subject.</summary>
        [BindProperty, Required, StringLength(150, MinimumLength = 1)]
        public string Subject { get; set; } = string.Empty;

        /// <summary>Gets or sets the plain-text message body.</summary>
        [BindProperty, Required, StringLength(4000, MinimumLength = 1)]
        public string Body { get; set; } = string.Empty;

        /// <summary>Displays the compose form, optionally pre-filling the recipient.</summary>
        public void OnGet(string? to = null)
        {
            if (!string.IsNullOrWhiteSpace(to))
            {
                Recipient = to;
            }
        }

        /// <summary>Validates input and sends the private message.</summary>
        public async Task<IActionResult> OnPostAsync()
        {
            if (!ModelState.IsValid)
            {
                return Page();
            }

            var senderId = User.FindFirstValue(ClaimTypes.NameIdentifier)!;
            var (success, errorMessage, _) = await _messageService.SendMessageAsync(
                senderId, Recipient, Subject, Body);

            if (!success)
            {
                ModelState.AddModelError(string.Empty, errorMessage ?? "Unable to send message.");
                return Page();
            }

            return RedirectToPage("Sent");
        }
    }
}
