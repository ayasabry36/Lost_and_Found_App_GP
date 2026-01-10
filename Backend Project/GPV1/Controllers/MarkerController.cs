using GPV1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
//using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;

namespace GPV1.Controllers
{
    [ApiController]
    [Route("api/markers")]
    [Authorize]
    public class MarkerController : ControllerBase
    {
        private readonly LostAndFoundContext _context;

        public MarkerController(LostAndFoundContext context)
        {
            _context = context;
        }
        private bool TryGetUserId(out int userId)
        {
            userId = 0;
            var idClaim = User.FindFirst(ClaimTypes.NameIdentifier) ?? User.FindFirst("sub");
            return idClaim != null && int.TryParse(idClaim.Value, out userId);
        }



        [HttpPost("bulk")]
        public async Task<IActionResult> AddMarkersBulk([FromBody] List<Marker> markers)
        {
            if (!TryGetUserId(out int userId))
                return Unauthorized(new { message = "Invalid user token." });
            if (markers == null || !markers.Any())
                return BadRequest(new { message = "No markers provided." });



            // التأكد من صلاحية الـ ItemId
            var itemIds = markers.Select(m => m.ItemId).Distinct().ToList();
            var existingItemIds = _context.Items
                                          .Where(i => itemIds.Contains(i.ItemId))
                                          .Select(i => i.ItemId)
                                          .ToHashSet();

            var invalidMarkers = markers.Where(m => !existingItemIds.Contains(m.ItemId)).ToList();
            if (invalidMarkers.Any())
                return BadRequest(new
                {
                    message = "Some markers have invalid ItemId(s).",
                    invalidItemIds = invalidMarkers.Select(m => m.ItemId).Distinct()
                });

            // حفظ الـ UserId في كل Marker
            foreach (var marker in markers)
            {
                marker.UserId = userId;
            }

            _context.Markers.AddRange(markers);
            await _context.SaveChangesAsync();

            return Ok(new { message = "Markers saved successfully." });
        }
    }
}
