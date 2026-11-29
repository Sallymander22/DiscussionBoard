using System.Security.Claims;
using DiscussionBoard.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using DiscussionBoard.Authorization;

namespace DiscussionBoard.Authorization
{
    public class ApplicationAuthorizationService : IApplicationAuthorizationService
    {
        private readonly IAuthorizationService _authorizationService;
        private readonly UserManager<ApplicationUser> _userManager;

        public ApplicationAuthorizationService(IAuthorizationService authorizationService, UserManager<ApplicationUser > userManager)
        {
            _authorizationService = authorizationService;
            _userManager = userManager;
        }

        public async Task<bool> CanEditAsync(ClaimsPrincipal principal, DiscussionBase resource)
        {
            if (principal?.Identity?.IsAuthenticated != true || resource == null)
            {
                return false;
            }

            var result = await _authorizationService.AuthorizeAsync(principal, resource,
                ApplicationAuthorizationPolicies.IsOwnerOrAdmin);

            return result.Succeeded;
        }

        public async Task<IdentityResult> AddRoleAsync(
            ClaimsPrincipal actingUser,
            string targetUserId,
            string roleName)
        {
            if (actingUser.Identity?.IsAuthenticated != true)
            {
                return IdentityResult.Failed();
            }

            var actingAccount = await _userManager.GetUserAsync(actingUser);

            if (actingAccount == null ||
                !await _userManager.IsInRoleAsync(
                    actingAccount,
                    ApplicationRoles.Admin))
            {
                return IdentityResult.Failed();
            }

            if (roleName != ApplicationRoles.Admin)
            {
                return IdentityResult.Failed();
            }

            var targetUser = await _userManager.FindByIdAsync(targetUserId);

            if (targetUser == null)
            {
                return IdentityResult.Failed();
            }

            return await _userManager.AddToRoleAsync(targetUser, roleName);
        }

        public async Task<IdentityResult> RemoveRoleAsync(
            ClaimsPrincipal actingUser,
            string targetUserId,
            string roleName)
        {
            if (actingUser.Identity?.IsAuthenticated != true)
            {
                return IdentityResult.Failed();
            }

            var actingAccount = await _userManager.GetUserAsync(actingUser);

            if (actingAccount == null ||
                !await _userManager.IsInRoleAsync(
                    actingAccount,
                    ApplicationRoles.Admin))
            {
                return IdentityResult.Failed();
            }

            if (roleName != ApplicationRoles.Admin)
            {
                return IdentityResult.Failed();
            }

            var targetUser = await _userManager.FindByIdAsync(targetUserId);

            if (targetUser == null)
            {
                return IdentityResult.Failed();
            }

            // Prevent admin from removing own role
            var actingUserId = _userManager.GetUserId(actingUser);

            if (actingUserId == targetUserId)
            {
                return IdentityResult.Failed();
            }

            // Prevent removal of last admin
            if (await _userManager.IsInRoleAsync(targetUser, ApplicationRoles.Admin))
            {
                var admins = await _userManager.GetUsersInRoleAsync(ApplicationRoles.Admin);

                if (admins.Count <= 1)
                {
                    return IdentityResult.Failed();
                }
            }

            return await _userManager.RemoveFromRoleAsync(targetUser, roleName);
        }
    }
}
