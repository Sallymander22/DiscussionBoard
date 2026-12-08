using System.ComponentModel.DataAnnotations;

namespace DiscussionBoard.Models
{
    public class PrivateMessage : EntityBase
    {
        [Required]
        public string SenderId { get; set; } = string.Empty;

        public ApplicationUser? Sender { get; set; }

        [Required]
        public string RecipientId { get; set; } = string.Empty;

        public ApplicationUser? Recipient { get; set; }

        [Required]
        [StringLength(150, MinimumLength = 1)]
        public string Subject { get; set; } = string.Empty;

        [Required]
        [StringLength(4000, MinimumLength = 1)]
        public string Body { get; set; } = string.Empty;

        public DateTime SentAt { get; set; } = DateTime.UtcNow;

        public bool IsRead { get; set; }
    }
}
