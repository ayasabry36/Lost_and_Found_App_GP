using System.ComponentModel.DataAnnotations.Schema;
using System.ComponentModel.DataAnnotations;

namespace GPV1.Models
{
    public class FinalMatch
    {
        [Key]
        public int Id { get; set; }

        // Lost Item relationship
        [ForeignKey("LostItem")]
        public int LostItemId { get; set; }
        public Item LostItem { get; set; }

        // Found Item relationship
        [ForeignKey("FoundItem")]
        public int FoundItemId { get; set; }
        public Item FoundItem { get; set; }

        public float Matching { get; set; }

        // User relationships
        [ForeignKey("LostUser")]
        public int LostUserId { get; set; }
        public User LostUser { get; set; }

        [ForeignKey("FoundUser")]
        public int FoundUserId { get; set; }
        public User FoundUser { get; set; }

        public int EquationType { get; set; } = 0;

        // Messages between the users (optional)
        public ICollection<Message>? Messages { get; set; }
    }
}
