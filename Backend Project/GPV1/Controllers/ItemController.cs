using GPV1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Net.Http;
using System.Security.Claims;
using System.Text.Json;
using System.Text;
using static GPV1.Models.Item;
using GPV1.Services;
using GPV1.DTOs;
using GPV1.Helpers;
using GPV1.Helpers;

namespace GPV1.Controllers
{
    [Route("api/items")]
    [ApiController]
    [Authorize]
    public class ItemController : ControllerBase
    {
        private readonly LostAndFoundContext _context;
        private readonly DescriptionGeneratorService _descriptionService;
        private readonly IHttpClientFactory _httpClientFactory;
        private readonly ILogger<ItemController> _logger;

        public ItemController(LostAndFoundContext context, DescriptionGeneratorService descriptionService, IHttpClientFactory httpClientFactory, ILogger<ItemController> logger)
        {

            _context = context;
            _descriptionService = descriptionService;
            _httpClientFactory = httpClientFactory;
            _logger = logger;
        }

        private bool TryGetUserId(out int userId)
        {
            userId = 0;
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            return idClaim != null && int.TryParse(idClaim.Value, out userId);
        }

        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetUserItems()
        {
            if (!TryGetUserId(out int userId))
                return Unauthorized(new { message = "Invalid user token." });

            var items = await _context.Items
                .Where(i => i.UserId == userId)
                .Include(i => i.User)
                .Include(i => i.SubSubCategory)
                    .ThenInclude(ssc => ssc.SubCategory)
                    .ThenInclude(sc => sc.Category)
                .Include(i => i.Markers)
                .ToListAsync();

            var result = new List<object>();

            foreach (var item in items)
            {
                //// ✅ فك التشفير قبل الاستخدام
                item.PhotoURL = EncryptionHelper.Decrypt(item.PhotoURL);

                // Get match information
                var matchInfo = await GetMatchInfoForItem(item.ItemId, item.Status);

                var itemData = new
                {
                    item.ItemId,
                    item.PhotoURL,
                    Markers = item.Markers.Select(m => new { m.Latitude, m.Longitude }),
                    item.Color,
                    item.Status,
                    item.UploadDate,
                    item.FinalDescription, // ✅ إضافة الوصف النهائي
                    UserName = item.User.Name,
                    CategoryName = item.SubSubCategory.SubCategory.Category.CatName,
                    SubCategoryName = item.SubSubCategory.SubCategory.SubCatName,
                    SubSubCategoryName = item.SubSubCategoryName,

                    CustomDescription = item.CustomDescription,
                    LostStartDateTime = item.Status == "Lost" ? item.LostStartDateTime : null,
                    LostEndDateTime = item.Status == "Lost" ? item.LostEndDateTime : null,
                    FoundDateTime = item.Status == "Found" ? item.FoundDateTime : null,

                    // Match information
                    MatchStatus = matchInfo.Status,
                    MatchedItemId = matchInfo.MatchedItemId,
                    MatchedUserName = matchInfo.MatchedUserName,
                    MatchingPercentage = matchInfo.MatchingPercentage,
                    MatchedItemStatus = matchInfo.MatchedItemStatus
                };

                result.Add(itemData);
            }

            return Ok(result);
        }

        private async Task<MatchInfo> GetMatchInfoForItem(int itemId, string itemStatus)
        {
            var matchInfo = new MatchInfo
            {
                Status = "In Processing",
                MatchedItemId = null,
                MatchedUserName = null,
                MatchingPercentage = null,
                MatchedItemStatus = null
            };

            FinalMatch? finalMatch = null;

            if (itemStatus == "Lost")
            {
                finalMatch = await _context.FinalMatchs
                    .Include(fm => fm.FoundItem)
                        .ThenInclude(fi => fi.User)
                    .FirstOrDefaultAsync(fm => fm.LostItemId == itemId);
            }
            else if (itemStatus == "Found")
            {
                finalMatch = await _context.FinalMatchs
                    .Include(fm => fm.LostItem)
                        .ThenInclude(li => li.User)
                    .FirstOrDefaultAsync(fm => fm.FoundItemId == itemId);
            }

            if (finalMatch != null)
            {
                matchInfo.MatchingPercentage = Math.Round(finalMatch.Matching * 100, 1);

                bool isMatched = false;

                if (finalMatch.EquationType == 2 && finalMatch.Matching >= 0.55863f)
                    isMatched = true;

                else if (finalMatch.EquationType == 1 && finalMatch.Matching >= 0.6f)
                    isMatched = true;

                if (isMatched)
                {
                    matchInfo.Status = "Matched";

                    if (itemStatus == "Lost")
                    {
                        matchInfo.MatchedItemId = finalMatch.FoundItemId;
                        matchInfo.MatchedUserName = finalMatch.FoundItem?.User?.Name;
                        matchInfo.MatchedItemStatus = "Found";
                    }
                    else
                    {
                        matchInfo.MatchedItemId = finalMatch.LostItemId;
                        matchInfo.MatchedUserName = finalMatch.LostItem?.User?.Name;
                        matchInfo.MatchedItemStatus = "Lost";
                    }
                }
            }

            return matchInfo;
        }

        // Post Item

        [HttpPost]
        public async Task<ActionResult<object>> PostItem(Item item)
        {
            if (!TryGetUserId(out int userId))
                return Unauthorized(new { message = "Invalid user token." });

            var selectedSubSubCategory = await _context.SubSubCategories
                .Include(ssc => ssc.SubCategory)
                .ThenInclude(sc => sc.Category)
                .FirstOrDefaultAsync(ssc => ssc.SubSubCategoryId == item.SubSubCategoryId);

            if (selectedSubSubCategory == null)
                return BadRequest(new { message = "Invalid SubSubCategoryId." });

            var now = DateTime.Now;

            // ✅ تحقق من الوقت بناءً على الحالة
            if (item.Status == "Lost")
            {
                if (!item.LostStartDateTime.HasValue || !item.LostEndDateTime.HasValue)
                    return BadRequest(new { message = "For 'Lost' status, start and end dates are required." });

                if (item.LostEndDateTime <= item.LostStartDateTime)
                    return BadRequest(new { message = "End date must be after the start date for 'Lost' items." });

                if (item.LostStartDateTime > now || item.LostEndDateTime > now)
                    return BadRequest(new { message = "Lost start/end dates cannot be in the future." });
            }

            if (item.Status == "Found")
            {
                if (!item.FoundDateTime.HasValue)
                    return BadRequest(new { message = "For 'Found' status, a specific date and time are required." });

                if (item.FoundDateTime > now)
                    return BadRequest(new { message = "Found date/time cannot be in the future." });
            }

            // ✅ معالجة اللون إذا كان Other
            if (item.Color?.Trim().ToLower() == "other")
            {
                if (string.IsNullOrWhiteSpace(item.CustomColor))
                    return BadRequest(new { message = "Please enter a color name when 'Other' is selected." });
                item.Color = item.CustomColor.Trim();
            }

            // ✅ تعيين بيانات المستخدم والتواريخ
            item.UserId = userId;
            item.UploadDate = now;

            // ✅ تعيين معرفات وأسماء التصنيفات
            item.CategoryId = selectedSubSubCategory.SubCategory.Category.CategoryId;
            item.SubCategoryId = selectedSubSubCategory.SubCategory.SubCategoryId;
            item.SubSubCategoryId = selectedSubSubCategory.SubSubCategoryId;

            item.CategoryName = selectedSubSubCategory.SubCategory.Category.CatName;
            item.SubCategoryName = selectedSubSubCategory.SubCategory.SubCatName;

            // ✅ معالجة SubSubCategoryName فقط
            if (selectedSubSubCategory.SubSubCatName == "Other")
            {
                if (string.IsNullOrWhiteSpace(item.CustomSubSubCategory))
                    return BadRequest(new { message = "Please enter a sub-sub-category name when 'Other' is selected." });
                item.SubSubCategoryName = item.CustomSubSubCategory.Trim();
            }
            else
            {
                item.SubSubCategoryName = selectedSubSubCategory.SubSubCatName;
            }

            // ✅ وصف مخصص مطلوب إذا كانت SubSubCategory = Other
            if (selectedSubSubCategory.SubSubCatName == "Other" && string.IsNullOrWhiteSpace(item.CustomDescription))
                return BadRequest(new { message = "Please provide a custom description for 'Other' category." });

            // ✅ وصف مخصص مطلوب بشكل عام
            if (string.IsNullOrWhiteSpace(item.CustomDescription))
                return BadRequest(new { message = "Description is required." });

            ////////////
            Console.WriteLine("✅ PhotoURL encrypted: " + item.PhotoURL);


            //تشفير الصوره
            if (!string.IsNullOrEmpty(item.PhotoURL))
                item.PhotoURL = EncryptionHelper.Encrypt(item.PhotoURL);


            //-********************************
            // ✅ توليد الوصف النهائي باستخدام الخدمة
            var plainFinalDescription = _descriptionService.GenerateDescription(
                item.CategoryName,
                item.SubCategoryName,
                item.SubSubCategoryName,
                item.Color.ToString(),
                item.CustomDescription
            );

            item.FinalDescription = EncryptionHelper.Encrypt(plainFinalDescription);

            // ✅ فك التشفير للإرسال إلى BLIP
            var decryptedFinalDescription = plainFinalDescription;

            // ✅ احفظ العنصر للحصول على ItemId
            _context.Items.Add(item);
            await _context.SaveChangesAsync();

            var decryptedPhotoUrl = EncryptionHelper.Decrypt(item.PhotoURL);


            // ✅ بناء بيانات BLIP
            var dto = new BlipProcessRequestDTO
            {
                ItemId = item.ItemId,
                UserId = userId,
                //PhotoUrl = item.PhotoURL,
                PhotoUrl = decryptedPhotoUrl,       
                //FinalDescription = item.FinalDescription
                FinalDescription = decryptedFinalDescription // ← إرسال النسخة المفكوكة هنا!

            };
            var json = JsonSerializer.Serialize(dto);
            // ✅ منطق المعالجة حسب الحالة
            var httpClient = _httpClientFactory.CreateClient();

            if (item.Status == "Found")
            {
                // ✅ Found لازم يرفع صورة
                if (string.IsNullOrEmpty(item.PhotoURL))
                {
                    _context.Items.Remove(item);
                    await _context.SaveChangesAsync();
                    return BadRequest(new { message = "Image is required for found items." });
                }

                // ✅ إرسال إلى BLIP
               
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync("http://localhost:5000/api/blip/process", content);
                var responseContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine("📥 Raw BLIP Response: " + responseContent);

                using var document = JsonDocument.Parse(responseContent);
                var root = document.RootElement;

                var matchStatus = root.GetProperty("result").GetProperty("matchStatus").GetString();

                var similarityScore = root.GetProperty("result").GetProperty("similarityScore").GetDouble();
                var generatedCaption = root.GetProperty("result").GetProperty("generatedCaption").GetString();

                Console.WriteLine("🔍 Match Status: " + matchStatus);
                Console.WriteLine("📊 Similarity Score: " + similarityScore);
                Console.WriteLine("🖼️ Generated Caption: " + generatedCaption);

                if (matchStatus == "not_matched")
                {
                    _context.Items.Remove(item);
                    await _context.SaveChangesAsync();

                    return BadRequest(new
                    {
                        message = "The image does not match the description. Please revise the description or choose another image."
                    });
                }
            }
            else if (item.Status == "Lost" && !string.IsNullOrEmpty(item.PhotoURL))
            {
                // ✅ Lost + صورة → نرسل إلى BLIP
               
                var content = new StringContent(json, Encoding.UTF8, "application/json");

                var response = await httpClient.PostAsync("http://localhost:5000/api/blip/process", content);
                var responseContent = await response.Content.ReadAsStringAsync();
                Console.WriteLine("📥 Raw BLIP Response: " + responseContent);

                using var document = JsonDocument.Parse(responseContent);
                var root = document.RootElement;

                var matchStatus = root.GetProperty("result").GetProperty("matchStatus").GetString();

                var similarityScore = root.GetProperty("result").GetProperty("similarityScore").GetDouble();
                var generatedCaption = root.GetProperty("result").GetProperty("generatedCaption").GetString();

                Console.WriteLine("🔍 Match Status: " + matchStatus);
                Console.WriteLine("📊 Similarity Score: " + similarityScore);
                Console.WriteLine("🖼️ Generated Caption: " + generatedCaption);

                if (matchStatus == "not_matched")
                {
                    _context.Items.Remove(item);
                    await _context.SaveChangesAsync();

                    return BadRequest(new
                    {
                        message = "The image does not match the description. Please revise the description or choose another image."
                    });
                }
            }


            // ✅ استعلام المرشحين المطابقين


            // ✅ إرسال المهام الخلفية
            _ = Task.Run(async () =>
            {
                Console.WriteLine("🚀 Background task started");
                try
                {
                    var contentBg = new StringContent(json, Encoding.UTF8, "application/json");
                    await httpClient.PostAsync("http://localhost:5000/api/Detection/detect", contentBg);

                    var batchDto = new BlipBatchCompareDTO
                    {
                        ItemId = item.ItemId,
                    };

                    var batchJson = JsonSerializer.Serialize(batchDto);
                    var batchContent = new StringContent(batchJson, Encoding.UTF8, "application/json");
                    await httpClient.PostAsync("http://localhost:5000/api/blip/batch-process", batchContent);

             

                    // ✅ استدعاء FinalMatch/calculate بعد اكتمال المعالجات
                    var oppositeItems = await _context.Items
                        .Where(i => i.Status != item.Status)
                        .ToListAsync();

                    foreach (var other in oppositeItems)
                    {
                        var matchDto = new FinalMatchDTO
                        {
                            LostItemId = item.Status == "Lost" ? item.ItemId : other.ItemId,
                            FoundItemId = item.Status == "Lost" ? other.ItemId : item.ItemId
                        };

                        var matchJson = JsonSerializer.Serialize(matchDto);
                        var matchContent = new StringContent(matchJson, Encoding.UTF8, "application/json");

                        var finalMatchClient = _httpClientFactory.CreateClient();
                        var matchResponse = await finalMatchClient.PostAsync("http://localhost:5000/api/FinalMatch/calculate", matchContent);
                        Console.WriteLine($"📡 FinalMatch API status code: {matchResponse.StatusCode}");
                        if (!matchResponse.IsSuccessStatusCode)
                        {
                            Console.WriteLine("❌ FinalMatch API failed for item " + item.ItemId);
                        }
                        else
                        {
                            Console.WriteLine("✅ FinalMatch calculated for item " + item.ItemId);
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine("❌ Background processing failed: " + ex.Message);
                }
            });


            // ✅ العنصر الجديد للتأكيد
            var newItem = await _context.Items
                .Include(i => i.User)
                .Where(i => i.ItemId == item.ItemId)
                .Select(i => new
                {
                    i.ItemId,
                    i.PhotoURL,
                    i.Markers,
                    i.CustomDescription,
                    i.FinalDescription,
                    i.Color,
                    i.Status,
                    i.UploadDate,
                    UserName = i.User.Name,
                    CategoryName = i.CategoryName,
                    SubCategoryName = i.SubCategoryName,
                    SubSubCategoryName = i.SubSubCategoryName,
                    LostStartDateTime = i.Status == "Lost" ? i.LostStartDateTime : null,
                    LostEndDateTime = i.Status == "Lost" ? i.LostEndDateTime : null,
                    FoundDateTime = i.Status == "Found" ? i.FoundDateTime : null
                })
                .FirstOrDefaultAsync();

            return CreatedAtAction(nameof(GetItem), new { id = item.ItemId }, newItem);
        }


        [HttpGet("{id}")]
        public async Task<ActionResult<object>> GetItem(int id)
        {
            var item = await _context.Items
                .Include(i => i.User)
                .Include(i => i.SubSubCategory)
                    .ThenInclude(ssc => ssc.SubCategory)
                    .ThenInclude(sc => sc.Category)
                .Include(i => i.Markers)
                .Where(i => i.ItemId == id)
                .FirstOrDefaultAsync();

            if (item == null)
                return NotFound(new { message = "Item not found." });

            //// ✅ فك التشفير
            string decryptedPhotoURL = string.IsNullOrEmpty(item.PhotoURL) ? null : EncryptionHelper.Decrypt(item.PhotoURL);
            
            ///////////////////
            Console.WriteLine("🔓 Decrypted PhotoURL: " + decryptedPhotoURL);


            // ✅ فك تشفير FinalDescription فقط
            var decryptedFinalDescription = EncryptionHelper.Decrypt(item.FinalDescription);

            // Get match information
            var matchInfo = await GetMatchInfoForItem(item.ItemId, item.Status);

            var result = new
            {
                item.ItemId,
                //item.PhotoURL,
                //PhotoURL = decryptedPhotoURL,
                //PhotoURL = decryptedPhotoURL == null ? null : $"http://192.168.1.11:5000/upload/{decryptedPhotoURL}",
                PhotoURL = string.IsNullOrEmpty(decryptedPhotoURL) ? null : $"http://192.168.1.11:5000/upload/{decryptedPhotoURL}",
                Markers = item.Markers.Select(m => new { m.Latitude, m.Longitude }),
                item.Color,
                item.Status,
                item.UploadDate,
                UserName = item.User.Name,
                CategoryName = item.SubSubCategory.SubCategory.Category.CatName,
                SubCategoryName = item.SubSubCategory.SubCategory.SubCatName,
                SubSubCategoryName = item.SubSubCategoryName,

                CustomDescription = item.CustomDescription,
                FinalDescription = decryptedFinalDescription,////////////////////
                LostStartDateTime = item.Status == "Lost" ? item.LostStartDateTime?.ToString("dd/MM/yyyy hh:mm tt") : null,
                LostEndDateTime = item.Status == "Lost" ? item.LostEndDateTime?.ToString("dd/MM/yyyy hh:mm tt") : null,
                FoundDateTime = item.Status == "Found" ? item.FoundDateTime?.ToString("dd/MM/yyyy hh:mm tt") : null,

                // Match information
                MatchStatus = matchInfo.Status,
                MatchedItemId = matchInfo.MatchedItemId,
                MatchedUserName = matchInfo.MatchedUserName,
                MatchingPercentage = matchInfo.MatchingPercentage,
                MatchedItemStatus = matchInfo.MatchedItemStatus
            };

            return Ok(result);
        }

        [HttpDelete("{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteItem(int id)
        {
            try
            {
                if (!TryGetUserId(out int userId))
                {
                    _logger.LogWarning("Unauthorized delete attempt - invalid token");
                    return Unauthorized(new { message = "Invalid user token." });
                }

                var item = await _context.Items
                    .Include(i => i.Markers)
                    .FirstOrDefaultAsync(i => i.ItemId == id);

                if (item == null)
                {
                    _logger.LogWarning($"Item with ID {id} not found for deletion");
                    return NotFound(new { message = "Item not found." });
                }

                if (item.UserId != userId)
                {
                    _logger.LogWarning($"User {userId} attempted to delete item {id} owned by user {item.UserId}");
                    return Unauthorized(new { message = "You are not authorized to delete this item." });
                }

                // ✅ Step 1: احصل على كل الـ Matches المرتبطة بالعنصر
                var relatedMatches = await _context.Matches
                    .Where(m => m.LostItemId == id || m.FoundItemId == id)
                    .ToListAsync();

                var relatedMatchIds = relatedMatches.Select(m => m.Id).ToList();

                // ✅ Step 2: احذف Notifications المرتبطة بهذه الـ Matches
                var relatedNotifications = _context.Notifications
                    .Where(n => relatedMatchIds.Contains(n.Id));
                _context.Notifications.RemoveRange(relatedNotifications);

                // ✅ Step 3: احذف الـ Matches نفسها
                _context.Matches.RemoveRange(relatedMatches);

                // ✅ Step 4: احذف الـ Markers المرتبطة
                if (item.Markers != null && item.Markers.Any())
                {
                    _context.Markers.RemoveRange(item.Markers);
                }

                // ✅ Step 5: احذف العنصر نفسه
                _context.Items.Remove(item);

                await _context.SaveChangesAsync();

                _logger.LogInformation($"Item {id} deleted successfully by user {userId}");
                return NoContent();
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, $"Error deleting item {id}");
                return StatusCode(500, new
                {
                    message = "Internal server error occurred while deleting item.",
                    details = ex.Message,
                    inner = ex.InnerException?.Message
                });
            }
        }






    }

    // Helper class for match information
    public class MatchInfo
    {
        public string Status { get; set; } = "In Processing";
        public int? MatchedItemId { get; set; }
        public string? MatchedUserName { get; set; }
        public double? MatchingPercentage { get; set; }
        public string? MatchedItemStatus { get; set; }
    }
}