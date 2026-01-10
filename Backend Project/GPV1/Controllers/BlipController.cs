using GPV1.Models;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using System.Text.Json;
using System.Text;
using Microsoft.EntityFrameworkCore;
using GPV1.Helpers;

namespace GPV1.Controllers
{
    [ApiController]
    [Route("api/[controller]")]
    public class BlipController : ControllerBase
    {
        private readonly LostAndFoundContext _context;
        private readonly HttpClient _httpClient;

        public BlipController(LostAndFoundContext context)
        {
            _context = context;
            _httpClient = new HttpClient();
        }

        [HttpPost("process")]
        public async Task<IActionResult> ProcessWithBlip([FromBody] BlipProcessRequestDTO dto)
        {
            var item = await _context.Items.FirstOrDefaultAsync(i => i.ItemId == dto.ItemId);
            if (item == null)
                return BadRequest("Item not found");

            var status = item.Status?.ToLower();
            var flaskUrl = "http://127.0.0.1:5051/process";

            if (status == "lost" && string.IsNullOrEmpty(dto.PhotoUrl))
            {
                return Ok(new { message = "Lost item submitted without photo. Skipping BLIP processing." });
            }

            if (status == "found" && string.IsNullOrEmpty(dto.PhotoUrl))
            {
                return BadRequest(new { message = "Photo is required for found items." });
            }

            var json = JsonSerializer.Serialize(dto);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(flaskUrl, content);
                if (!response.IsSuccessStatusCode)
                    return StatusCode(500, "Flask processing failed");

                var flaskResult = await response.Content.ReadFromJsonAsync<FlaskProcessResult>(new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                });

                if (flaskResult != null)
                {
                    var existing = await _context.descimgmatchs.FirstOrDefaultAsync(d => d.ItemId == flaskResult.ItemId);
                    if (existing != null)
                        _context.descimgmatchs.Remove(existing);

                    _context.descimgmatchs.Add(new desc_img_match
                    {
                        ItemId = flaskResult.ItemId,
                        UserId = flaskResult.UserId,
                        GeneratedCaption = flaskResult.GeneratedCaption,
                        SimilarityScore = (decimal)flaskResult.SimilarityScore,
                        MatchStatus = flaskResult.MatchStatus,
                        CreatedAt = DateTime.Now
                    });
                    await _context.SaveChangesAsync();

                    var existsInItems = await _context.Items.AnyAsync(i => i.ItemId == flaskResult.ItemId);
                    if (existsInItems)
                    {
                        _context.BlipProcessedItems.Add(new BlipProcessedItem
                        {
                            ItemId = flaskResult.ItemId,
                            UserId = flaskResult.UserId,
                            FinalDescription = dto.FinalDescription ?? flaskResult.GeneratedCaption,
                            PhotoUrl = dto.PhotoUrl,
                            ProcessedAt = DateTime.Now
                        });
                        await _context.SaveChangesAsync();
                    }

                    return Ok(new { message = "Processed and saved", result = flaskResult });
                }

                return BadRequest("Flask result is empty");
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { message = "Error", error = ex.Message });
            }
        }

        //[HttpPost("batch-process")]
        //public async Task<IActionResult> BatchCompare([FromBody] BlipBatchCompareDTO dto)
        //{
        //    var flaskUrl = "http://127.0.0.1:5051/batch_process";

        //    var mainItem = await _context.Items.FirstOrDefaultAsync(i => i.ItemId == dto.ItemId);
        //    if (mainItem == null)
        //        return BadRequest("Item not found");

        //    var mainStatus = mainItem.Status.ToLower();
        //    var candidates = new List<object>();

        //    if (mainStatus == "lost")
        //    {
        //        var foundItems = await _context.Items
        //            .Where(i => i.Status.ToLower() == "found" && !string.IsNullOrEmpty(i.PhotoURL))
        //            .ToListAsync();

        //        foreach (var item in foundItems)
        //        {
        //            string decryptedPhotoUrl = EncryptionHelper.Decrypt(item.PhotoURL);

        //            candidates.Add(new
        //            {
        //                ItemId = item.ItemId,
        //                UserId = item.UserId,
        //                //PhotoUrl = item.PhotoURL

        //                PhotoUrl = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}"
        //            });
        //        }
        //    }
        //    else if (mainStatus == "found")
        //    {
        //        var lostItems = await _context.Items
        //            .Where(i => i.Status.ToLower() == "lost" && !string.IsNullOrEmpty(i.FinalDescription))
        //            .ToListAsync();

        //        foreach (var item in lostItems)
        //        {
        //            candidates.Add(new
        //            {
        //                ItemId = item.ItemId,
        //                UserId = item.UserId,
        //                FinalDescription = item.FinalDescription
        //            });
        //        }
        //    }
        //    else
        //    {
        //        return BadRequest("Invalid item status");
        //    }

        //    // بناء الطلب للـ Flask
        //    var flaskRequest = new Dictionary<string, object>
        //    {
        //        ["ItemId"] = mainItem.ItemId,
        //        ["UserId"] = mainItem.UserId,
        //        ["Status"] = mainStatus,
        //        ["Candidates"] = candidates
        //    };

        //    // لو Lost: FinalDescription دائمًا، PhotoUrl إذا موجود
        //    if (mainStatus == "lost")
        //    {
        //        flaskRequest["FinalDescription"] = mainItem.FinalDescription;

        //        if (!string.IsNullOrEmpty(mainItem.PhotoURL))

        //            flaskRequest["PhotoUrl"] = mainItem.PhotoURL;
        //    }

        //    // لو Found: لازم PhotoUrl، ووصف لو موجود
        //    else if (mainStatus == "found")
        //    {
        //        if (string.IsNullOrEmpty(mainItem.PhotoURL))
        //            return BadRequest(new { message = "Found item must have a photo." });

        //        flaskRequest["PhotoUrl"] = mainItem.PhotoURL;

        //        if (!string.IsNullOrEmpty(mainItem.FinalDescription))
        //            flaskRequest["FinalDescription"] = mainItem.FinalDescription;
        //    }


        //    var json = JsonSerializer.Serialize(flaskRequest);
        //    var content = new StringContent(json, Encoding.UTF8, "application/json");

        //    try
        //    {
        //        var response = await _httpClient.PostAsync(flaskUrl, content);
        //        if (!response.IsSuccessStatusCode)
        //            return StatusCode(500, "Flask batch comparison failed");

        //        var flaskResult = await response.Content.ReadAsStringAsync();
        //        var parsed = JsonDocument.Parse(flaskResult);
        //        var results = parsed.RootElement.GetProperty("Results").EnumerateArray();

        //        foreach (var result in results)
        //        {
        //            var comparedItemId = result.GetProperty("ComparedItemId").GetInt32();
        //            var comparedUserId = result.GetProperty("ComparedUserId").GetInt32();
        //            var similarity = (decimal)result.GetProperty("SimilarityScore").GetDouble();

        //            if (mainItem.UserId == comparedUserId)
        //                continue;

        //            var match = new blipmatch
        //            {
        //                lost_user = (mainStatus == "lost") ? mainItem.UserId.Value : comparedUserId,
        //                lost_item_id = (mainStatus == "lost") ? mainItem.ItemId : comparedItemId,
        //                found_user = (mainStatus == "found") ? mainItem.UserId.Value : comparedUserId,
        //                found_item_id = (mainStatus == "found") ? mainItem.ItemId : comparedItemId,
        //                SimilarityScore = similarity
        //            };

        //            _context.blipmatches.Add(match);
        //        }

        //        await _context.SaveChangesAsync();
        //        return Ok(new { message = "Batch results saved", count = results.Count() });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}

        //[HttpPost("batch-process")]
        //public async Task<IActionResult> BatchCompare([FromBody] BlipBatchCompareDTO dto)
        //{
        //    var flaskUrl = "http://127.0.0.1:5051/batch_process";

        //    var mainItem = await _context.Items.FirstOrDefaultAsync(i => i.ItemId == dto.ItemId);
        //    if (mainItem == null)
        //        return BadRequest("Item not found");

        //    var mainStatus = mainItem.Status.ToLower();
        //    var candidates = new List<object>();

        //    if (mainStatus == "lost")
        //    {
        //        var foundItems = await _context.Items
        //            .Where(i => i.Status.ToLower() == "found" && !string.IsNullOrEmpty(i.PhotoURL))
        //            .ToListAsync();

        //        foreach (var item in foundItems)
        //        {
        //            var decryptedPhotoUrl = EncryptionHelper.Decrypt(item.PhotoURL);

        //            candidates.Add(new
        //            {
        //                ItemId = item.ItemId,
        //                UserId = item.UserId,
        //                PhotoUrl = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}"
        //            });
        //        }
        //    }
        //    else if (mainStatus == "found")
        //    {
        //        var lostItems = await _context.Items
        //            .Where(i => i.Status.ToLower() == "lost" && !string.IsNullOrEmpty(i.FinalDescription))
        //            .ToListAsync();

        //        foreach (var item in lostItems)
        //        {
        //            var decryptedDescription = EncryptionHelper.Decrypt(item.FinalDescription);
        //            candidates.Add(new
        //            {
        //                ItemId = item.ItemId,
        //                UserId = item.UserId,
        //                FinalDescription = decryptedDescription
        //            });
        //        }
        //    }
        //    else
        //    {
        //        return BadRequest("Invalid item status");
        //    }

        //    var flaskRequest = new Dictionary<string, object>
        //    {
        //        ["ItemId"] = mainItem.ItemId,
        //        ["UserId"] = mainItem.UserId,
        //        ["Status"] = mainStatus,
        //        ["Candidates"] = candidates
        //    };

        //    if (mainStatus == "lost")
        //    {
        //        flaskRequest["FinalDescription"] = EncryptionHelper.Decrypt(mainItem.FinalDescription);

        //        if (!string.IsNullOrEmpty(mainItem.PhotoURL))
        //        {
        //            var decryptedPhotoUrl = EncryptionHelper.Decrypt(mainItem.PhotoURL);
        //            flaskRequest["PhotoUrl"] = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}";
        //        }
        //    }
        //    else if (mainStatus == "found")
        //    {
        //        if (string.IsNullOrEmpty(mainItem.PhotoURL))
        //            return BadRequest(new { message = "Found item must have a photo." });

        //        var decryptedPhotoUrl = EncryptionHelper.Decrypt(mainItem.PhotoURL);
        //        flaskRequest["PhotoUrl"] = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}";

        //        if (!string.IsNullOrEmpty(mainItem.FinalDescription))
        //        {
        //            flaskRequest["FinalDescription"] = EncryptionHelper.Decrypt(mainItem.FinalDescription);
        //        }
        //    }

        //    var json = JsonSerializer.Serialize(flaskRequest);
        //    var content = new StringContent(json, Encoding.UTF8, "application/json");

        //    try
        //    {
        //        var response = await _httpClient.PostAsync(flaskUrl, content);
        //        if (!response.IsSuccessStatusCode)
        //            return StatusCode(500, "Flask batch comparison failed");

        //        var flaskResult = await response.Content.ReadAsStringAsync();
        //        var parsed = JsonDocument.Parse(flaskResult);
        //        var results = parsed.RootElement.GetProperty("Results").EnumerateArray();

        //        foreach (var result in results)
        //        {
        //            var comparedItemId = result.GetProperty("ComparedItemId").GetInt32();
        //            var comparedUserId = result.GetProperty("ComparedUserId").GetInt32();
        //            var similarity = (decimal)result.GetProperty("SimilarityScore").GetDouble();

        //            if (mainItem.UserId == comparedUserId)
        //                continue;

        //            var match = new blipmatch
        //            {
        //                lost_user = (mainStatus == "lost") ? mainItem.UserId.Value : comparedUserId,
        //                lost_item_id = (mainStatus == "lost") ? mainItem.ItemId : comparedItemId,
        //                found_user = (mainStatus == "found") ? mainItem.UserId.Value : comparedUserId,
        //                found_item_id = (mainStatus == "found") ? mainItem.ItemId : comparedItemId,
        //                SimilarityScore = similarity
        //            };

        //            _context.blipmatches.Add(match);
        //        }

        //        await _context.SaveChangesAsync();
        //        return Ok(new { message = "Batch results saved", count = results.Count() });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}


        //[HttpPost("batch-process")]
        //public async Task<IActionResult> BatchCompare([FromBody] BlipBatchCompareDTO dto)
        //{
        //    var flaskUrl = "http://127.0.0.1:5051/batch_process";

        //    var mainItem = await _context.Items.FirstOrDefaultAsync(i => i.ItemId == dto.ItemId);
        //    if (mainItem == null)
        //        return BadRequest("Item not found");

        //    var mainStatus = mainItem.Status.ToLower();
        //    var candidates = new List<object>();

        //    if (mainStatus == "lost")
        //    {
        //        var foundItems = await _context.Items
        //            .Where(i => i.Status.ToLower() == "found" && !string.IsNullOrEmpty(i.PhotoURL))
        //            .ToListAsync();

        //        foreach (var item in foundItems)
        //        {
        //            var decryptedPhotoUrl = EncryptionHelper.Decrypt(item.PhotoURL);
        //            candidates.Add(new
        //            {
        //                ItemId = item.ItemId,
        //                UserId = item.UserId,
        //                PhotoUrl = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}"
        //            });
        //        }
        //    }
        //    else if (mainStatus == "found")
        //    {
        //        var lostItems = await _context.Items
        //            .Where(i => i.Status.ToLower() == "lost" && !string.IsNullOrEmpty(i.FinalDescription))
        //            .ToListAsync();

        //        foreach (var item in lostItems)
        //        {
        //            var decryptedDesc = EncryptionHelper.Decrypt(item.FinalDescription);
        //            candidates.Add(new
        //            {
        //                ItemId = item.ItemId,
        //                UserId = item.UserId,
        //                FinalDescription = decryptedDesc
        //            });
        //        }
        //    }
        //    else
        //    {
        //        return BadRequest("Invalid item status");
        //    }

        //    var flaskRequest = new Dictionary<string, object>
        //    {
        //        ["ItemId"] = mainItem.ItemId,
        //        ["UserId"] = mainItem.UserId,
        //        ["Status"] = mainStatus,
        //        ["Candidates"] = candidates
        //    };

        //    if (mainStatus == "lost")
        //    {
        //        flaskRequest["FinalDescription"] = EncryptionHelper.Decrypt(mainItem.FinalDescription);

        //        if (!string.IsNullOrEmpty(mainItem.PhotoURL))
        //        {
        //            var decryptedPhotoUrl = EncryptionHelper.Decrypt(mainItem.PhotoURL);
        //            flaskRequest["PhotoUrl"] = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}";
        //        }
        //    }
        //    //else if (mainStatus == "found")
        //    //{
        //    //    if (string.IsNullOrEmpty(mainItem.PhotoURL))
        //    //        return BadRequest(new { message = "Found item must have a photo." });

        //    //    var decryptedPhotoUrl = EncryptionHelper.Decrypt(mainItem.PhotoURL);
        //    //    flaskRequest["PhotoUrl"] = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}";

        //    //    if (!string.IsNullOrEmpty(mainItem.FinalDescription))
        //    //        flaskRequest["FinalDescription"] = EncryptionHelper.Decrypt(mainItem.FinalDescription);
        //    //}

        //    else if (mainStatus == "found")
        //    {
        //        if (string.IsNullOrEmpty(mainItem.PhotoURL))
        //            return BadRequest(new { message = "Found item must have a photo." });

        //        var decryptedPhotoUrl = EncryptionHelper.Decrypt(mainItem.PhotoURL);
        //        flaskRequest["PhotoUrl"] = $"http://192.168.137.225:5000/upload/{decryptedPhotoUrl}";

        //        if (!string.IsNullOrEmpty(mainItem.FinalDescription))
        //            flaskRequest["FinalDescription"] = EncryptionHelper.Decrypt(mainItem.FinalDescription);
        //    }


        //    var json = JsonSerializer.Serialize(flaskRequest);
        //    var content = new StringContent(json, Encoding.UTF8, "application/json");

        //    try
        //    {
        //        var response = await _httpClient.PostAsync(flaskUrl, content);
        //        if (!response.IsSuccessStatusCode)
        //            return StatusCode(500, "Flask batch comparison failed");

        //        var flaskResult = await response.Content.ReadAsStringAsync();
        //        var parsed = JsonDocument.Parse(flaskResult);
        //        var results = parsed.RootElement.GetProperty("Results").EnumerateArray();

        //        foreach (var result in results)
        //        {
        //            var comparedItemId = result.GetProperty("ComparedItemId").GetInt32();
        //            var comparedUserId = result.GetProperty("ComparedUserId").GetInt32();
        //            var similarity = (decimal)result.GetProperty("SimilarityScore").GetDouble();

        //            if (mainItem.UserId == comparedUserId)
        //                continue;

        //            var match = new blipmatch
        //            {
        //                lost_user = (mainStatus == "lost") ? mainItem.UserId.Value : comparedUserId,
        //                lost_item_id = (mainStatus == "lost") ? mainItem.ItemId : comparedItemId,
        //                found_user = (mainStatus == "found") ? mainItem.UserId.Value : comparedUserId,
        //                found_item_id = (mainStatus == "found") ? mainItem.ItemId : comparedItemId,
        //                SimilarityScore = similarity
        //            };

        //            _context.blipmatches.Add(match);
        //        }

        //        await _context.SaveChangesAsync();
        //        return Ok(new { message = "Batch results saved", count = results.Count() });
        //    }
        //    catch (Exception ex)
        //    {
        //        return StatusCode(500, new { error = ex.Message });
        //    }
        //}

        [HttpPost("batch-process")]
        public async Task<IActionResult> BatchCompare([FromBody] BlipBatchCompareDTO dto)
        {
            var flaskUrl = "http://127.0.0.1:5051/batch_process";

            var mainItem = await _context.Items.FirstOrDefaultAsync(i => i.ItemId == dto.ItemId);
            if (mainItem == null)
                return BadRequest("Item not found");

            var mainStatus = mainItem.Status.ToLower();
            var candidates = new List<object>();

            if (mainStatus == "lost")
            {
                var foundItems = await _context.Items
                    .Where(i => i.Status.ToLower() == "found" && !string.IsNullOrEmpty(i.PhotoURL))
                    .ToListAsync();

                foreach (var item in foundItems)
                {
                    var decryptedPhotoUrl = EncryptionHelper.Decrypt(item.PhotoURL);

                    if (!decryptedPhotoUrl.StartsWith("http"))
                        decryptedPhotoUrl = $"http://192.168.1.11:5000/upload/{decryptedPhotoUrl}";

                    candidates.Add(new
                    {
                        ItemId = item.ItemId,
                        UserId = item.UserId,
                        //PhotoUrl = $"http://192.168.1.11:5000/upload/{decryptedPhotoUrl}"
                        PhotoUrl = decryptedPhotoUrl

                    });
                }
            }
            else if (mainStatus == "found")
            {
                var lostItems = await _context.Items
                    .Where(i => i.Status.ToLower() == "lost" && !string.IsNullOrEmpty(i.FinalDescription))
                    .ToListAsync();

                foreach (var item in lostItems)
                {
                    var decryptedDesc = EncryptionHelper.Decrypt(item.FinalDescription);
                    candidates.Add(new
                    {
                        ItemId = item.ItemId,
                        UserId = item.UserId,
                        FinalDescription = decryptedDesc
                    });
                }
            }
            else
            {
                return BadRequest("Invalid item status");
            }

            var flaskRequest = new Dictionary<string, object>
            {
                ["ItemId"] = mainItem.ItemId,
                ["UserId"] = mainItem.UserId,
                ["Status"] = mainStatus,
                ["Candidates"] = candidates
            };

            if (!string.IsNullOrEmpty(mainItem.FinalDescription))
            {
                flaskRequest["FinalDescription"] = EncryptionHelper.Decrypt(mainItem.FinalDescription);
            }

            if (!string.IsNullOrEmpty(mainItem.PhotoURL))
            {
                var decryptedPhotoUrl = EncryptionHelper.Decrypt(mainItem.PhotoURL);
                if (!decryptedPhotoUrl.StartsWith("http"))
                    decryptedPhotoUrl = $"http://192.168.1.11:5000/upload/{decryptedPhotoUrl}";
                flaskRequest["PhotoUrl"] = decryptedPhotoUrl;
            }

            var json = JsonSerializer.Serialize(flaskRequest);
            var content = new StringContent(json, Encoding.UTF8, "application/json");

            try
            {
                var response = await _httpClient.PostAsync(flaskUrl, content);
                if (!response.IsSuccessStatusCode)
                    return StatusCode(500, "Flask batch comparison failed");

                var flaskResult = await response.Content.ReadAsStringAsync();
                var parsed = JsonDocument.Parse(flaskResult);
                var results = parsed.RootElement.GetProperty("Results").EnumerateArray();

                foreach (var result in results)
                {
                    var comparedItemId = result.GetProperty("ComparedItemId").GetInt32();
                    var comparedUserId = result.GetProperty("ComparedUserId").GetInt32();
                    var similarity = (decimal)result.GetProperty("SimilarityScore").GetDouble();

                    if (mainItem.UserId == comparedUserId)
                        continue;

                    var match = new blipmatch
                    {
                        lost_user = (mainStatus == "lost") ? mainItem.UserId.Value : comparedUserId,
                        lost_item_id = (mainStatus == "lost") ? mainItem.ItemId : comparedItemId,
                        found_user = (mainStatus == "found") ? mainItem.UserId.Value : comparedUserId,
                        found_item_id = (mainStatus == "found") ? mainItem.ItemId : comparedItemId,
                        SimilarityScore = similarity
                    };

                    _context.blipmatches.Add(match);
                }

                await _context.SaveChangesAsync();
                return Ok(new { message = "Batch results saved", count = results.Count() });
            }
            catch (Exception ex)
            {
                return StatusCode(500, new { error = ex.Message });
            }
        }
    



    public class FlaskProcessResult
        {
            public int UserId { get; set; }
            public int ItemId { get; set; }
            public string GeneratedCaption { get; set; }
            public double SimilarityScore { get; set; }
            public string MatchStatus { get; set; }
        }
    }

}