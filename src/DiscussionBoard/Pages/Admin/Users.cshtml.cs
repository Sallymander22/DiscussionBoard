using DiscussionBoard.Authorization;
using DiscussionBoard.Models; // Adjust to your ApplicationUser namespace
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Mvc.Rendering;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Pages.Admin // Adjust to match your folder path
{
    [Authorize(Roles = ApplicationRoles.Admin)]
    public class UsersModel : PageModel
    {
        private readonly UserManager<ApplicationUser> _userManager;
        private readonly IApplicationAuthorizationService _authorizationService;

        public UsersModel(
            UserManager<ApplicationUser> userManager,
            IApplicationAuthorizationService authorizationService)
        {
            _userManager = userManager;
            _authorizationService = authorizationService;
        }

        // Bound Properties
        [BindProperty]
        public string? SelectedUserId { get; set; }

        [BindProperty]
        public string? TargetUserId { get; set; }

        [BindProperty]
        public string? Role { get; set; }

        [BindProperty]
        public string? ActionType { get; set; }

        // Display Properties
        public List<SelectListItem> UserOptions { get; set; } = new();
        public ApplicationUser? SelectedUser { get; set; }
        public bool IsSelectedUserAdmin { get; set; }
        public string? StatusMessage { get; set; }
        public string? ErrorMessage { get; set; }

        public async Task<IActionResult> OnGetAsync()
        {
            await LoadPageDataAsync();
            return Page();
        }

        // Form 1 Handler: Load Selected User
        public async Task<IActionResult> OnPostAsync()
        {
            if (string.IsNullOrWhiteSpace(SelectedUserId))
            {
                ErrorMessage = "Please select a user from the dropdown.";
                await LoadPageDataAsync();
                return Page();
            }

            await LoadPageDataAsync();

            if (SelectedUser == null)
            {
                ErrorMessage = "The selected user could not be found.";
            }

            return RedirectToPage(new
            {
                SelectedUserId
            });
        }

        // Form 2 Handler: Add or Remove Admin Role
        public async Task<IActionResult> OnPostUpdateRoleAsync()
        {
            if (string.IsNullOrWhiteSpace(TargetUserId) || Role != ApplicationRoles.Admin)
            {
                ErrorMessage = "Invalid user or role specified.";
                await LoadPageDataAsync();
                return Page();
            }

            IdentityResult result;

            if (ActionType == "Add")
            {
                result = await _authorizationService.AddRoleAsync(
                    User, TargetUserId, ApplicationRoles.Admin);
            }
            else if (ActionType == "Remove")
            {
                result = await _authorizationService.RemoveRoleAsync(
                    User, TargetUserId, ApplicationRoles.Admin);
            }
            else
            {
                ErrorMessage = "Invalid action requested.";
                SelectedUserId = TargetUserId;
                await LoadPageDataAsync();
                return Page();
            }

            if (result.Succeeded)
            {
                StatusMessage = ActionType == "Add"
                    ? "Admin role successfully granted."
                    : "Admin role successfully removed.";
            }
            else
            {
                StatusMessage = ErrorMessage ?? "Failed to update the user's role.";

            }

            return RedirectToPage(new
            {
                SelectedUserId = TargetUserId
            });
        }

        private async Task LoadPageDataAsync()
        {
            var users = await _userManager.Users
                .OrderBy(u => u.DisplayName)
                .ToListAsync();

            UserOptions = users.Select(u => new SelectListItem
            {
                Value = u.Id,
                Text = $"{u.DisplayName} ({u.Email})"
            }).ToList();

            if (!string.IsNullOrWhiteSpace(SelectedUserId))
            {
                SelectedUser = await _userManager.FindByIdAsync(SelectedUserId);

                if (SelectedUser != null)
                {
                    IsSelectedUserAdmin = await _userManager.IsInRoleAsync(
                        SelectedUser, ApplicationRoles.Admin);
                }
            }
        }

        public async Task<IActionResult> OnPostAddAsync()
        {
            await _authorizationService.AddRoleAsync(
                User,
                SelectedUserId!,
                ApplicationRoles.Admin);

            return RedirectToPage();
        }

        public async Task<IActionResult> OnPostRemoveAsync()
        {
            await _authorizationService.RemoveRoleAsync(
                User,
                SelectedUserId!,
                ApplicationRoles.Admin);

            return RedirectToPage();
        }
    }
}
