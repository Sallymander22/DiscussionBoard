using DiscussionBoard.Data;
using DiscussionBoard.Models;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Services;

public class ForumService
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<ForumService>? _logger;

    public ForumService(ApplicationDbContext context)
    {
        _context = context;
        _logger = null;
    }

    public ForumService(ApplicationDbContext context, ILogger<ForumService> logger)
    {
        _context = context;
        _logger = logger;
    }

    public async Task<IReadOnlyList<Forum>> GetAllAsync()
    {
        return await _context.Forums
            .Where(f => !f.IsDeleted)
            .ToListAsync();
    }

    public async Task AddAsync(Forum forum)
    {
        try
        {
            _context.Forums.Add(forum);
            await _context.SaveChangesAsync();

            _logger?.LogInformation(
                "Forum {ForumId} created with name {ForumName}",
                forum.Id,
                forum.Name);
        }
        catch (Exception ex)
        {
            _logger?.LogError(ex, "Error occurred while saving forum named {ForumName}.", forum.Name);
            throw;
        }
    }
}
