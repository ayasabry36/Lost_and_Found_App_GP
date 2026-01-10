using System;
using System.ComponentModel.DataAnnotations;

namespace GPV1.Models
{
    public enum MessageType
    {
        Text,
        Image,
        File,
        Voice
    }

    public class ChatMessage
    {
        public int Id { get; set; } 
        public int SenderId { get; set; }
        public int ReceiverId { get; set; }
        public string? Text { get; set; }
        public string? AttachmentUrl { get; set; }
        public MessageType Type { get; set; } = MessageType.Text;
        public DateTime Timestamp { get; set; }
        public bool IsDelivered { get; set; } // ✅ NEW

        public bool IsRead { get; set; }
    }
}
