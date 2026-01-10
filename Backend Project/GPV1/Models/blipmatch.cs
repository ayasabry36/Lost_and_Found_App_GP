using System.ComponentModel.DataAnnotations;

namespace GPV1.Models
{
    public class blipmatch
    {
        [Key]
        public int Id { get; set; }
        public int lost_user { get; set; }
        public int lost_item_id { get; set; }
        public int found_user { get; set; }
        public int found_item_id { get; set; }
        public decimal SimilarityScore { get; set; }
    }
}
