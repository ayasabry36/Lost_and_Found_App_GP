using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GPV1.Models
{
    public class Match
    {
        [Key]
        public int Id { get; set; }

        [ForeignKey("LostItem")]
        public int LostItemId { get; set; }
        public Item LostItem { get; set; }

        [ForeignKey("FoundItem")]
        public int FoundItemId { get; set; }
        public Item FoundItem { get; set; }

        public float TimeSimilarity { get; set; }
        public float LocationSimilarity { get; set; }

        [ForeignKey("LostUser")]
        public int LostUserId { get; set; }
        public User LostUser { get; set; }

        [ForeignKey("FoundUser")]
        public int FoundUserId { get; set; }
        public User FoundUser { get; set; }

        public ICollection<Message>? Messages { get; set; }
    }
}