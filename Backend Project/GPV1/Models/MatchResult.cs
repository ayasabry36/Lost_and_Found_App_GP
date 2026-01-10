namespace GPV1.Models
{
    public class MatchResult
    {
        public int Id { get; set; }
        public int LostItemId { get; set; }
        public int FoundItemId { get; set; }
        public int LostUserId { get; set; }
        public int FoundUserId { get; set; }
        public float Similarity { get; set; }

        public DateTime CreatedAt { get; set; }
    }

}
