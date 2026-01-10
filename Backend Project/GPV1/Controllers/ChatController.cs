using GPV1.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using System.Linq;
using System.Security.Claims;

[ApiController]
[Route("api/[controller]")]
public class ChatController : ControllerBase
{
    private readonly LostAndFoundContext _dbContext;

    public ChatController(LostAndFoundContext dbContext)
    {
        _dbContext = dbContext;
    }

    // ✅ Get unique chat partners with basic info
    [HttpGet("partners")]
    [Authorize]
    public async Task<IActionResult> GetChatPartners()
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdStr, out int userId))
            return Unauthorized();

        var recentChats = await _dbContext.ChatMessages
            .Where(m => m.SenderId == userId || m.ReceiverId == userId)
            .GroupBy(m => m.SenderId == userId ? m.ReceiverId : m.SenderId)
            .Select(g => new
            {
                PartnerId = g.Key,
                LastMessage = g.OrderByDescending(m => m.Timestamp).FirstOrDefault(),
                UnreadCount = g.Count(m => m.ReceiverId == userId && !m.IsRead)
            })
            .ToListAsync();

        var partnerIds = recentChats.Select(r => r.PartnerId).ToList();

        var users = await _dbContext.Users
            .Where(u => partnerIds.Contains(u.UserId))
            .ToDictionaryAsync(u => u.UserId, u => new
            {
                u.UserId,
                u.Name,
                u.ProfilePictureUrl
            });

        var response = recentChats.Select(chat => new
        {
            User = users[chat.PartnerId],
            LastMessageText = chat.LastMessage?.Text ?? "",
            LastMessageTime = chat.LastMessage?.Timestamp,
            UnreadCount = chat.UnreadCount
        });

        return Ok(response);
    }


    // ✅ Get message history with a partner
    [HttpGet("history/{partnerId}")]
    [Authorize]
    public async Task<IActionResult> GetHistory(int partnerId)
    {
        var userIdStr = User.FindFirst(ClaimTypes.NameIdentifier)?.Value;

        if (!int.TryParse(userIdStr, out int userId))
            return Unauthorized();

        var messages = await _dbContext.ChatMessages
            .Where(m =>
                (m.SenderId == userId && m.ReceiverId == partnerId) ||
                (m.SenderId == partnerId && m.ReceiverId == userId))
            .OrderBy(m => m.Timestamp)
            .Select(m => new
            {
                m.Id,
                m.SenderId,
                m.ReceiverId,
                m.Text,
                m.AttachmentUrl,
                m.Type,
                m.Timestamp,
                m.IsRead,
                m.IsDelivered

            })
            .ToListAsync();

        return Ok(messages);
    }

}
