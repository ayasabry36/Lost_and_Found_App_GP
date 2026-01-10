namespace GPV1.Models
{
    public class BlipProcessedItem
    {
        public int Id { get; set; }
        public int ItemId { get; set; }
        public int UserId { get; set; }
        public string FinalDescription { get; set; }
        public string PhotoUrl { get; set; }
        public DateTime ProcessedAt { get; set; } = DateTime.Now;
    }

}
