using System;
using System.Linq;
using System.Threading.Tasks;
using Microsoft.EntityFrameworkCore;
using DiscussionBoard.Data;

namespace DiscussionBoard.Services;

public class UserProfileService : IUserProfileService
{
    private readonly ApplicationDbContext _context;

    public UserProfileService(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<bool> IsDisplayNameAvailableAsync(string displayName, string? excludeUserId = null)
    {
        // Trim the submitted name
        if (displayName == null) return false;
        var trimmedName = displayName.Trim();

        // Reject if outside the 2–60 character range
        if (trimmedName.Length < 2 || trimmedName.Length > 60)
        {
            return false;
        }

        //Perform a case-insensitive database lookup
        var query = _context.Users.AsQueryable();

        // If excludeUserId is provided, ignore that specific user record
        if (!string.IsNullOrEmpty(excludeUserId))
        {
            query = query.Where(u => u.Id != excludeUserId);
        }

        // Check if any other user has this display name (case-insensitive)
        bool nameExists = await query.AnyAsync(u =>
            u.DisplayName != null && u.DisplayName.ToLower() == trimmedName.ToLower());

        // Return true only if the name is valid and available (not taken)
        return !nameExists;
    }
}
