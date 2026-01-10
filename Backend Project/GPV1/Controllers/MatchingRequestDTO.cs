using GPV1.DTOs;

namespace GPV1.Controllers
{
    internal class MatchingRequestDTO
    {
        public List<ItemBoxDto> LostItems { get; set; }
        public List<ItemBoxDto> FoundItems { get; set; }
    }
}