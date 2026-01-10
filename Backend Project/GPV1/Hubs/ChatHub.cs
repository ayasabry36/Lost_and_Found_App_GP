using Microsoft.AspNetCore.SignalR;
using System.Collections.Concurrent;
using GPV1.Models;
using Microsoft.EntityFrameworkCore;

public class ChatHub : Hub
{
    private static readonly ConcurrentDictionary<int, string> _connections = new();
    private readonly LostAndFoundContext _dbContext;

    public ChatHub(LostAndFoundContext dbContext)
    {
        _dbContext = dbContext;
    }

    public override async Task OnConnectedAsync()
    {
        if (int.TryParse(Context.UserIdentifier, out int userId))
        {
            _connections[userId] = Context.ConnectionId;
        }

        await base.OnConnectedAsync();
    }

    public override async Task OnDisconnectedAsync(Exception exception)
    {
        if (int.TryParse(Context.UserIdentifier, out int userId))
        {
            _connections.TryRemove(userId, out _);
        }

        await base.OnDisconnectedAsync(exception);
    }

    // ✅ إرسال رسالة
    public async Task SendMessageToUser(string toUserId, string? message, string? attachmentUrl = null, MessageType type = MessageType.Text)
    {
        var fromUserId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(fromUserId)) return;

        if (!int.TryParse(fromUserId, out int senderId) || !int.TryParse(toUserId, out int receiverId))
            return;

        var chatMessage = new ChatMessage
        {
            SenderId = senderId,
            ReceiverId = receiverId,
            Text = message,
            AttachmentUrl = attachmentUrl,
            Type = type,
            Timestamp = DateTime.UtcNow,
            IsRead = false
        };

        _dbContext.ChatMessages.Add(chatMessage);
        await _dbContext.SaveChangesAsync();

        await Clients.User(toUserId).SendAsync(
            "ReceiveMessage",
            senderId.ToString(),
            message,
            attachmentUrl,
            (int)type,
            chatMessage.Timestamp,
            chatMessage.IsRead,
            chatMessage.Id
        );

        // ✅ After sending to receiver, set IsDelivered to true
        chatMessage.IsDelivered = true;
        await _dbContext.SaveChangesAsync();
    }


    // ✅ مؤشر الكتابة
    public async Task SendTypingNotification(string toUserId)
    {
        var fromUserId = Context.UserIdentifier;
        if (string.IsNullOrEmpty(fromUserId)) return;

        await Clients.User(toUserId).SendAsync("UserTyping", fromUserId);
    }

    public async Task<List<ChatMessage>> GetChatHistory(string userId)
    {
        var currentUserIdStr = Context.UserIdentifier;

        if (string.IsNullOrEmpty(currentUserIdStr) || !int.TryParse(currentUserIdStr, out int currentUserId))
            return new List<ChatMessage>();

        if (!int.TryParse(userId, out int otherUserId))
            return new List<ChatMessage>();

        var messages = await _dbContext.ChatMessages
            .Where(m =>
                (m.SenderId == currentUserId && m.ReceiverId == otherUserId) ||
                (m.SenderId == otherUserId && m.ReceiverId == currentUserId))
            .OrderBy(m => m.Timestamp)
            .ToListAsync();

        return messages;
    }


    // ✅ تعيين الرسائل كمقروءة
    public async Task MarkMessagesAsRead(string senderId)
    {
        var receiverIdStr = Context.UserIdentifier;
        if (!int.TryParse(senderId, out int senderInt) || !int.TryParse(receiverIdStr, out int receiverInt))
            return;

        var unreadMessages = await _dbContext.ChatMessages
            .Where(m => m.SenderId == senderInt &&
                        m.ReceiverId == receiverInt &&
                        !m.IsRead)
            .ToListAsync();

        foreach (var msg in unreadMessages)
        {
            msg.IsRead = true;
        }

        await _dbContext.SaveChangesAsync();

        // ✅ Notify sender that messages were read
        if (_connections.TryGetValue(senderInt, out var senderConnection))
        {
            await Clients.Client(senderConnection).SendAsync(
                "MessagesMarkedAsRead",
                receiverInt.ToString()
            );
        }
    }



}
