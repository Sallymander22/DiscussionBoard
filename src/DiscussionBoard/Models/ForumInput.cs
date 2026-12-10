using System.ComponentModel.DataAnnotations;

namespace DiscussionBoard.Models;

public class ForumInput
{
    public const int MaxNameLength = 100;
    public const int MinNameLength = 3;

    [Required]
    [StringLength(MaxNameLength, MinimumLength = MinNameLength, ErrorMessage = "Forum name must be between 3 and 100 characters.")]
    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }
}
