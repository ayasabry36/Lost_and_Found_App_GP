//using GPV1.Models;
//using Microsoft.AspNetCore.Mvc;
//using System.Text.Json;
//using System.Text;
//using Microsoft.EntityFrameworkCore;
//using GPV1.Models.GPV1.Models;

//namespace GPV1.Controllers
//{
//    [Route("api/[controller]")]
//    [ApiController]
//    public class DetectionController : ControllerBase
//    {
//        private readonly LostAndFoundContext _context;

//        public DetectionController(LostAndFoundContext context)
//        {
//            _context = context;
//        }
//        [HttpPost("detect")]
//        public async Task<IActionResult> DetectFromBlipProcessed()
//        {
//            try
//            {
//                var client = new HttpClient
//                {
//                    Timeout = TimeSpan.FromMinutes(5) // مهم عشان ما يحصلش Timeout
//                };

//                var items = await _context.Items
//                    .Where(b => !_context.ItemBoundingBoxes.Any(bbox => bbox.ItemId == b.ItemId))
//                    .Select(b => new {
//                        b.ItemId,
//                        b.UserId,
//                        b.PhotoURL,
//                        b.FinalDescription
//                    })
//                    .Distinct() // لو حابب تتأكد من عدم التكرار
//                    .ToListAsync();

//                // ✅ فلترة الصور اللي تم عمل box ليها قبل كده (عن طريق PhotoUrl كمان لو محتاج)
//                var photoUrlsWithBoxes = await _context.ItemBoundingBoxes
//                    .Join(_context.Items,
//                        bbox => bbox.ItemId,
//                        blip => blip.ItemId,
//                        (bbox, blip) => blip.PhotoURL)
//                    .Distinct()
//                    .ToListAsync();

//                var filteredItems = items
//                    .Where(i => !photoUrlsWithBoxes.Contains(i.PhotoURL))
//                    .ToList();

//                if (!filteredItems.Any())
//                    return Ok(new { message = "No items to process" });

//                var request = new { items = filteredItems };
//                var json = JsonSerializer.Serialize(request);
//                var content = new StringContent(json, Encoding.UTF8, "application/json");

//                var response = await client.PostAsync("http://127.0.0.1:5050/detect_multiple_boxes", content);

//                if (!response.IsSuccessStatusCode)
//                    return StatusCode(500, "Failed to call Flask service");

//                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
//                var flaskResponse = await response.Content.ReadFromJsonAsync<FlaskMultipleResponse>(options);

//                foreach (var result in flaskResponse.Results)
//                {
//                    if (result.box == null || result.box.Count == 0)
//                        continue;

//                    var box = result.box[0];
//                    _context.ItemBoundingBoxes.Add(new ItemBoundingBox
//                    {
//                        ItemId = result.itemId,
//                        UserId = result.userId,
//                        BoxX1 = box[0],
//                        BoxY1 = box[1],
//                        BoxX2 = box[2],
//                        BoxY2 = box[3]
//                    });
//                }

//                await _context.SaveChangesAsync();

//                return Ok(new
//                {
//                    message = "Detection from BLIP processed items complete",
//                    processed = flaskResponse.Results.Count
//                });
//            }
//            catch (Exception ex)
//            {
//                return StatusCode(500, new { message = $"Server error: {ex.Message}" });
//            }
//        }


//        // DTO to receive the response
//        public class FlaskMultipleResponse
//        {
//            public List<DetectionResult> Results { get; set; }
//        }

//        public class DetectionResult
//        {
//            public int itemId { get; set; }
//            public int userId { get; set; }
//            public List<List<float>> box { get; set; }
//        }

//    }
//}

using GPV1.Models;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using GPV1.Models.GPV1.Models;
using GPV1.Helpers;

namespace GPV1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class DetectionController : ControllerBase
    {
        private readonly LostAndFoundContext _context;

        public DetectionController(LostAndFoundContext context)
        {
            _context = context;
        }

        [HttpPost("detect")]
        public async Task<IActionResult> DetectFromBlipProcessed()
        {
            try
            {
                var client = new HttpClient
                {
                    Timeout = TimeSpan.FromMinutes(5)
                };

                var items = await _context.Items
                    .Where(b => !_context.ItemBoundingBoxes.Any(bbox => bbox.ItemId == b.ItemId))
                    .Select(b => new
                    {
                        b.ItemId,
                        b.UserId,
                        PhotoURL = EncryptionHelper.Decrypt(b.PhotoURL),
                        FinalDescription = EncryptionHelper.Decrypt(b.FinalDescription)
                    })
                    .Distinct()
                    .ToListAsync();

                var photoUrlsWithBoxes = await _context.ItemBoundingBoxes
                    .Join(_context.Items,
                        bbox => bbox.ItemId,
                        blip => blip.ItemId,
                        (bbox, blip) => EncryptionHelper.Decrypt(blip.PhotoURL))
                    .Distinct()
                    .ToListAsync();

                var filteredItems = items
                    .Where(i => !photoUrlsWithBoxes.Contains(i.PhotoURL))
                    .ToList();

                if (!filteredItems.Any())
                    return Ok(new { message = "No items to process" });

                var request = new { items = filteredItems };
                var json = JsonSerializer.Serialize(request);
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await client.PostAsync("http://127.0.0.1:5050/detect_multiple_boxes", content);

                if (!response.IsSuccessStatusCode)
                    return StatusCode(500, "Failed to call Flask service");

                var options = new JsonSerializerOptions { PropertyNameCaseInsensitive = true };
                var flaskResponse = await response.Content.ReadFromJsonAsync<FlaskMultipleResponse>(options);

                foreach (var result in flaskResponse.Results)
                {
                    if (result.box == null || result.box.Count == 0)
                        continue;

                    var box = result.box[0];
                    _context.ItemBoundingBoxes.Add(new ItemBoundingBox
                    {
                        ItemId = result.itemId,
                        UserId = result.userId,
                        BoxX1 = box[0],
                        BoxY1 = box[1],
                        BoxX2 = box[2],
                        BoxY2 = box[3]
                    });
                }

                await _context.SaveChangesAsync();

                return Ok(new
                {
                    message = "Detection from BLIP processed items complete",
                    processed = flaskResponse.Results.Count
                });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = $"Server error: {ex.Message}" });
            }
        }

        public class FlaskMultipleResponse
        {
            public List<DetectionResult> Results { get; set; }
        }

        public class DetectionResult
        {
            public int itemId { get; set; }
            public int userId { get; set; }
            public List<List<float>> box { get; set; }
        }
    }
}
