using DiscussionBoard.Models;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace DiscussionBoard.Data;

/// <summary>
/// Application EF Core database context.
/// </summary>
public class ApplicationDbContext : IdentityDbContext<ApplicationUser>
{
    /// <summary>Initializes a new instance of <see cref="ApplicationDbContext"/>.</summary>
    public ApplicationDbContext(DbContextOptions<ApplicationDbContext> options) : base(options) { }

    /// <summary>Gets or sets the forums table.</summary>
    public DbSet<Forum> Forums { get; set; }

    /// <summary>Gets or sets the discussion threads table.</summary>
    public DbSet<DiscussionThread> DiscussionThreads { get; set; }

    /// <summary>Gets or sets the posts table.</summary>
    public DbSet<Post> Posts { get; set; }

    /// <summary>Gets or sets the private messages table.</summary>
    public DbSet<PrivateMessage> PrivateMessages { get; set; }

    /// <summary>Configures entity relationships and delete behaviors.</summary>
    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);

        builder.Entity<Post>()
            .HasOne(p => p.ParentPost)
            .WithMany(p => p.Replies)
            .HasForeignKey(p => p.ParentPostId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PrivateMessage>()
            .HasOne(m => m.Sender)
            .WithMany()
            .HasForeignKey(m => m.SenderId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PrivateMessage>()
            .HasOne(m => m.Recipient)
            .WithMany()
            .HasForeignKey(m => m.RecipientId)
            .OnDelete(DeleteBehavior.Restrict);

        builder.Entity<PrivateMessage>().HasIndex(m => new { m.RecipientId, m.SentAt });
        builder.Entity<PrivateMessage>().HasIndex(m => new { m.SenderId, m.SentAt });
    }
}
