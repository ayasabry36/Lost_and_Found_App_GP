using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Text.Json;
using System.Text;
using System.Net.Http;
using GPV1.Models;
using System.Threading.Tasks;
using System.Collections.Generic;
using System.Linq;
using GPV1.Helpers;

[Route("api/[controller]")]
[ApiController]
public class SimilarityController : ControllerBase
{
    private readonly LostAndFoundContext _context;
    private readonly HttpClient _httpClient;

    public SimilarityController(LostAndFoundContext context)
    {
        _context = context;
        _httpClient = new HttpClient();
    }

    [HttpPost("compare")]
    public async Task<IActionResult> CompareItems()
    {
        var lostItems = await _context.Items
            .Where(i => i.Status == "Lost")
            .Select(i => new ItemSimilarityDTO
            {
                item_id = i.ItemId,
                user_id = i.UserId ?? 0,
                lost_start_datetime = i.LostStartDateTime,
                lost_end_datetime = i.LostEndDateTime,
                markers = i.Markers.Select(m => new MarkerDTO
                {
                    Latitude = m.Latitude,
                    Longitude = m.Longitude
                }).ToList()
            })
            .ToListAsync();

        var foundItems = await _context.Items
            .Where(i => i.Status == "Found")
            .Select(i => new ItemSimilarityDTO
            {
                item_id = i.ItemId,
                user_id = i.UserId ?? 0,
                found_datetime = i.FoundDateTime,
                markers = i.Markers.Select(m => new MarkerDTO
                {
                    Latitude = m.Latitude,
                    Longitude = m.Longitude
                }).ToList()
            })
            .ToListAsync();

        var payload = new
        {
            lost_items = lostItems,
            found_items = foundItems
        };

        var json = JsonSerializer.Serialize(payload, new JsonSerializerOptions
        {
            DefaultIgnoreCondition = System.Text.Json.Serialization.JsonIgnoreCondition.WhenWritingNull
        });

        var content = new StringContent(json, Encoding.UTF8, "application/json");

        var response = await _httpClient.PostAsync("http://127.0.0.1:5002/compare", content);
        if (!response.IsSuccessStatusCode)
            return StatusCode(500, "Failed to get response from Flask.");

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var flaskResult = await response.Content.ReadFromJsonAsync<FlaskResult>(options);

        if (flaskResult?.Results != null)
        {
            foreach (var res in flaskResult.Results)
            {
                // ❌ تجاهل المقارنة بين عناصر نفس اليوزر
                if (res.lost_user == res.found_user)
                    continue;

                var existingMatch = await _context.Matches.FirstOrDefaultAsync(m =>
                    m.LostItemId == res.lost_item_id &&
                    m.FoundItemId == res.found_item_id &&
                    m.LostUserId == res.lost_user &&
                    m.FoundUserId == res.found_user);

                if (existingMatch == null)
                {
                    _context.Matches.Add(new Match
                    {
                        LostItemId = res.lost_item_id,
                        FoundItemId = res.found_item_id,
                        LostUserId = res.lost_user,
                        FoundUserId = res.found_user,
                        TimeSimilarity = res.time_similarity,
                        LocationSimilarity = res.location_similarity
                    });
                }
                else if (existingMatch.TimeSimilarity != res.time_similarity ||
                         existingMatch.LocationSimilarity != res.location_similarity)
                {
                    existingMatch.TimeSimilarity = res.time_similarity;
                    existingMatch.LocationSimilarity = res.location_similarity;
                    _context.Matches.Update(existingMatch);
                }
            }

            await _context.SaveChangesAsync();
            return Ok(flaskResult.Results);
        }

        return BadRequest("No results returned from Flask.");
    }

    [HttpPost("compare-description")]
    public async Task<IActionResult> CompareDescriptions()
    {
        var lostItems = await _context.Items
            .Where(i => i.Status == "Lost")
            .Select(i => new DescriptionSimilarityDTO
            {
                item_id = i.ItemId,
                user_id = i.UserId ?? 0,
                description = EncryptionHelper.Decrypt(i.FinalDescription)
            }).ToListAsync();

        var foundItems = await _context.Items
            .Where(i => i.Status == "Found")
            .Select(i => new DescriptionSimilarityDTO
            {
                item_id = i.ItemId,
                user_id = i.UserId ?? 0,
                description = EncryptionHelper.Decrypt(i.FinalDescription)
            }).ToListAsync();

        var payload = new { lost_items = lostItems, found_items = foundItems };

        var json = JsonSerializer.Serialize(payload);
        var content = new StringContent(json, Encoding.UTF8, "application/json");
        var response = await _httpClient.PostAsync("http://127.0.0.1:5002/compare-description", content);

        if (!response.IsSuccessStatusCode)
            return StatusCode(500, "Flask failed");

        var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
        var flaskResult = await response.Content.ReadFromJsonAsync<DescriptionFlaskResult>(options);

        if (flaskResult?.Results != null)
        {
            foreach (var res in flaskResult.Results)
            {
                // ❌ تجاهل المقارنة بين عناصر نفس اليوزر
                if (res.lost_user == res.found_user)
                    continue;

                var existing = await _context.DescriptionMatches.FirstOrDefaultAsync(m =>
                    m.LostItemId == res.lost_item_id &&
                    m.FoundItemId == res.found_item_id &&
                    m.LostUserId == res.lost_user &&
                    m.FoundUserId == res.found_user);

                if (existing == null)
                {
                    _context.DescriptionMatches.Add(new DescriptionMatch
                    {
                        LostItemId = res.lost_item_id,
                        FoundItemId = res.found_item_id,
                        LostUserId = res.lost_user,
                        FoundUserId = res.found_user,
                        DescriptionSimilarity = res.description_similarity
                    });
                }
                else if (existing.DescriptionSimilarity != res.description_similarity)
                {
                    existing.DescriptionSimilarity = res.description_similarity;
                    _context.DescriptionMatches.Update(existing);
                }
            }

            await _context.SaveChangesAsync();
            return Ok(flaskResult.Results);
        }

        return BadRequest("No description results");
    }
}
