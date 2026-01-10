using System.Text.Json.Serialization;

namespace GPV1.DTOs
{
    public class MatchingResultDto
    {

        [JsonPropertyName("lost_item_id")]
        public int LostItemId { get; set; }

        [JsonPropertyName("found_item_id")]
        public int FoundItemId { get; set; }

        [JsonPropertyName("lost_user_id")]
        public int LostUserId { get; set; }

        [JsonPropertyName("found_user_id")]
        public int FoundUserId { get; set; }

        [JsonPropertyName("similarity")]

        public float Similarity { get; set; }

    }
}
