using System.Text.Json.Serialization;
using GPV1.DTOs;

namespace GPV1.Models
{
    public class MatchResponseDto
    {

        [JsonPropertyName("match_count")]
        public int MatchCount { get; set; }

        [JsonPropertyName("matches")]
        public List<MatchingResultDto> Matches { get; set; }
    }
}
