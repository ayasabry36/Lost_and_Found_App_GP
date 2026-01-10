using GPV1.DTOs;
using GPV1.Models;

public class MatchingService
{
    private readonly HttpClient _http;

    public MatchingService()
    {
        _http = new HttpClient();
        _http.BaseAddress = new Uri("http://127.0.0.1:5004"); // Flask base URL
    }

    public async Task<List<MatchingResultDto>> MatchItemsAsync(List<ItemBoxDto> lostItems, List<ItemBoxDto> foundItems)
    {
        var request = new MatchingRequestDto
        {
            LostItems = lostItems,
            FoundItems = foundItems
        };

        var response = await _http.PostAsJsonAsync("/match", request);
        response.EnsureSuccessStatusCode();

        var result = await response.Content.ReadAsStringAsync();
        Console.WriteLine("Flask response raw JSON:");
        Console.WriteLine(result);


        // استخدم النوع الجديد هنا
        var parsed = await response.Content.ReadFromJsonAsync<MatchResponseDto>();

        return parsed?.Matches ?? new List<MatchingResultDto>();
    }
}
