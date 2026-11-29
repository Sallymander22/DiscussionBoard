using DiscussionBoard.Authorization;
using DiscussionBoard.Models;
using DiscussionBoard.Services;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using DiscussionBoard.Authorization;

namespace DiscussionBoard.Pages.Discussions;

[Authorize]
public class ThreadEditModel : PageModel
{
    private readonly DiscussionThreadService _threadService;
    private readonly IApplicationAuthorizationService _authorizationService;

    [BindProperty]
    public DiscussionEditViewModel Input { get; set; } = new();


    public ThreadEditModel(
        DiscussionThreadService threadService,
        IApplicationAuthorizationService authorizationService)
    {
        _threadService = threadService;
        _authorizationService = authorizationService;
    }

    public async Task<IActionResult> OnGetAsync(int id)
    {
        var thread = await _threadService.GetAsync(id);

        if (thread == null)
        {
            return NotFound();
        }

        if (!await _authorizationService.CanEditAsync(User, thread))
        {
            return Forbid();
        }

        return Page();
    }

    public async Task<IActionResult> OnPostAsync(int id)
    {
        var thread = await _threadService.GetAsync(id);

        if (thread == null)
        {
            return NotFound();
        }

        if (!await _authorizationService.CanEditAsync(User, thread))
        {
            return Forbid();
        }

        if (!ModelState.IsValid)
        {
            return Page();
        }

        thread.Title = Input.Title;
        thread.Content = Input.Content;

        await _threadService.UpdateAsync(thread);

        return RedirectToPage("/Discussions/Details",
            new { id = thread.Id });
    }
}
