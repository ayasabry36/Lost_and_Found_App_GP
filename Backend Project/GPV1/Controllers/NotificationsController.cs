using GPV1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Threading.Tasks;

namespace GPV1.Controllers
{
    [Route("api/notifications")]
    [ApiController]
    [Authorize]
    public class NotificationController : ControllerBase
    {
        private readonly LostAndFoundContext _context;

        public NotificationController(LostAndFoundContext context)
        {
            _context = context;
        }

        private bool TryGetUserId(out int userId)
        {
            userId = 0;
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            return idClaim != null && int.TryParse(idClaim.Value, out userId);
        }

        // ✅ جلب جميع الإشعارات الخاصة بالمستخدم الحالي
        [HttpGet]
        public async Task<ActionResult<IEnumerable<object>>> GetUserNotifications()
        {
            if (!TryGetUserId(out int userId))
                return Unauthorized(new { message = "Invalid user token." });

            var notifications = await _context.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .Select(n => new
                {
                    n.Id,
                    n.Message,
                    n.IsRead,
                    CreatedAt = n.CreatedAt.ToString("yyyy-MM-dd HH:mm:ss")
                })
                .ToListAsync();

            return Ok(notifications);
        }

        // ✅ تحديث حالة الإشعار إلى "مقروء"
        [HttpPut("{id}")]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            if (!TryGetUserId(out int userId))
                return Unauthorized(new { message = "Invalid user token." });

            var notification = await _context.Notifications
                .FirstOrDefaultAsync(n => n.Id == id && n.UserId == userId);

            if (notification == null)
                return NotFound(new { message = "Notification not found." });

            notification.IsRead = true;
            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}
