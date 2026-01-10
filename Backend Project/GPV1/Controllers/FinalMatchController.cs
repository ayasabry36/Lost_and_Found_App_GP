using GPV1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace GPV1.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class FinalMatchController : ControllerBase
    {
        private readonly LostAndFoundContext _context;

        public FinalMatchController(LostAndFoundContext context)
        {
            _context = context;
        }

        [HttpPost("bulk-calculate")]
        public async Task<IActionResult> CalculateAllFinalMatches()
        {
            var lostItems = await _context.Items.Where(i => i.Status == "Lost").ToListAsync();
            var foundItems = await _context.Items.Where(i => i.Status == "Found").ToListAsync();

            int count = 0;

            foreach (var lost in lostItems)
            {
                foreach (var found in foundItems)
                {
                    if (lost.UserId == found.UserId)
                        continue;

                    var imgMatch = await _context.ItemMatches
                        .FirstOrDefaultAsync(m => m.LostItemId == lost.ItemId && m.FoundItemId == found.ItemId);

                    var textMatch = await _context.DescriptionMatches
                        .FirstOrDefaultAsync(t => t.LostItemId == lost.ItemId && t.FoundItemId == found.ItemId);

                    var blipMatch = await _context.blipmatches
                        .FirstOrDefaultAsync(b => b.lost_item_id == lost.ItemId && b.found_item_id == found.ItemId);

                    var timeMatch = await _context.Matches
                        .FirstOrDefaultAsync(t => t.LostItemId == lost.ItemId && t.FoundItemId == found.ItemId);

                    var locationMatch = await _context.Matches
                        .FirstOrDefaultAsync(t => t.LostItemId == lost.ItemId && t.FoundItemId == found.ItemId);

                    if (textMatch == null || blipMatch == null || locationMatch == null || timeMatch == null)
                        continue;

                    float finalScore;
                    int equationType;

                    if (timeMatch.TimeSimilarity == 0f || locationMatch.LocationSimilarity == 0f)
                    {
                        finalScore = 0f;
                        equationType = 0;
                    }
                    else if (imgMatch == null || imgMatch.Similarity >= 1f)
                    {
                        finalScore =
                            (0.3818f * (float)textMatch.DescriptionSimilarity) +
                            (0.1182f * (float)blipMatch.SimilarityScore) +
                            (0.25f * (float)locationMatch.LocationSimilarity) +
                            (0.25f * (float)timeMatch.TimeSimilarity);
                        equationType = 2;
                    }
                    else
                    {
                        finalScore =
                            (0.3463f * (float)imgMatch.Similarity) +
                            (0.1537f * (float)textMatch.DescriptionSimilarity) +
                            (0.25f * (float)locationMatch.LocationSimilarity) +
                            (0.25f * (float)timeMatch.TimeSimilarity);
                        equationType = 1;
                    }


                    var existingFinal = await _context.FinalMatchs
                        .FirstOrDefaultAsync(f =>
                            f.LostItemId == lost.ItemId &&
                            f.FoundItemId == found.ItemId);

                    if (existingFinal != null)
                    {
                        if (Math.Abs(existingFinal.Matching - finalScore) > 0.0001f)
                        {
                            existingFinal.Matching = finalScore;
                            _context.FinalMatchs.Update(existingFinal);
                            await _context.SaveChangesAsync();
                        }

                        continue;
                    }

                    var finalMatch = new FinalMatch
                    {
                        LostItemId = lost.ItemId,
                        FoundItemId = found.ItemId,
                        Matching = finalScore,
                        LostUserId = lost.UserId ?? 0,
                        FoundUserId = found.UserId ?? 0,
                        EquationType = equationType // ✅ إضافة نوع المعادلة
                    };

                    _context.FinalMatchs.Add(finalMatch);
                    await _context.SaveChangesAsync();
                    count++;

                    bool shouldNotify = false;
                    string lostMsg = $"We found your lost item! Final match: {finalScore * 100:F1}%";
                    string foundMsg = $"You matched someone's lost item! Final match: {finalScore * 100:F1}%";

                    if (imgMatch == null || imgMatch.Similarity >= 1f)
                    {
                        // Second equation
                        if (finalScore >= 0.55863f)
                            shouldNotify = true;
                    }
                    else
                    {
                        // First equation
                        if (finalScore >= 0.6f)
                            shouldNotify = true;
                    }

                    if (shouldNotify)
                    {
                        if (!await NotificationExistsAsync(finalMatch.LostUserId, lostMsg))
                            await AddNotificationAsync(finalMatch.LostUserId, lostMsg, finalMatch.FoundUserId, finalMatch.Id);

                        if (!await NotificationExistsAsync(finalMatch.FoundUserId, foundMsg))
                            await AddNotificationAsync(finalMatch.FoundUserId, foundMsg, finalMatch.LostUserId, finalMatch.Id);
                    }
                }
            }

            return Ok(new { message = $"✅ Done. {count} final matches calculated and saved." });
        }

        private async Task<bool> NotificationExistsAsync(int userId, string message)
        {
            return await _context.Notifications.AnyAsync(n =>
                n.UserId == userId &&
                n.Message == message);
        }

        private async Task AddNotificationAsync(int userId, string message, int relatedUserId, int matchId)
        {
            var notification = new Notification
            {
                UserId = userId,
                Message = message,
                CreatedAt = DateTime.Now,
                IsRead = false,
                IsShown = false,
                RelatedUserId = relatedUserId,
                MatchId = matchId
            };

            _context.Notifications.Add(notification);
            await _context.SaveChangesAsync();
        }

        [HttpGet("notifications/new")]
        [Authorize]
        public async Task<IActionResult> GetNewNotifications()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId && !n.IsRead)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return Ok(notifications);
        }

        [HttpPut("notifications/{id}/mark-shown")]
        [Authorize]
        public async Task<IActionResult> MarkNotificationAsShown(int id)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

            if (notification == null)
                return NotFound("Notification not found or you don't have permission to access it.");

            notification.IsRead = true;
            notification.IsShown = true;
            _context.Notifications.Update(notification);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpDelete("notifications/{id}")]
        [Authorize]
        public async Task<IActionResult> DeleteNotification(int id)
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

            if (notification == null)
                return NotFound("Notification not found or you don't have permission to delete it.");

            _context.Notifications.Remove(notification);
            await _context.SaveChangesAsync();

            return NoContent();
        }

        [HttpGet("notifications/all")]
        [Authorize]
        public async Task<IActionResult> GetAllUserNotifications()
        {
            var userId = GetUserId();
            if (userId == null) return Unauthorized();

            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ToListAsync();

            return Ok(notifications);
        }

        private int? GetUserId()
        {
            var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;
            return int.TryParse(userIdStr, out int userId) ? userId : (int?)null;
        }
    }
}
