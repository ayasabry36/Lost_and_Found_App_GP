namespace GPV1.Models
{ 
    public class desc_img_match
    {
        public int Id { get; set; }
        public int ItemId { get; set; }
        public int UserId { get; set; }
        public string GeneratedCaption { get; set; }
        public decimal SimilarityScore { get; set; }
        public string MatchStatus { get; set; }
        public DateTime CreatedAt { get; set; }

        public Item Item { get; set; }
    }
}
