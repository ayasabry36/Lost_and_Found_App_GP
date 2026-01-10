using System.ComponentModel.DataAnnotations;

namespace GPV1.Models
{
    public class Message
    {
        [Key]
        public int MessageId { get; set; } // Primary Key

        [Required(ErrorMessage = "Match ID is required.")]
        public int MatchId { get; set; } // Foreign Key

        [Required(ErrorMessage = "Sender ID is required.")]
        public int SenderId { get; set; } // Foreign Key

        [Required(ErrorMessage = "Receiver ID is required.")]
        public int ReceiverId { get; set; } // Foreign Key

        [Required(ErrorMessage = "Message content is required.")]
        [StringLength(1000, ErrorMessage = "Message content cannot exceed 1000 characters.")]
        public string Content { get; set; } = string.Empty;

      
        [Required(ErrorMessage = "Timestamp is required.")]
        public DateTime Timestamp { get; set; } = DateTime.UtcNow;


        // Navigation Properties
        public Match? Match { get; set; }
        public User? Sender { get; set; }
        public User? Receiver { get; set; }
    }
}
