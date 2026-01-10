using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace GPV1.Models
{
    public class Notification
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public int UserId { get; set; }

        [ForeignKey("UserId")]
        public User User { get; set; }

        [Required]
        public string Message { get; set; }

        public bool IsRead { get; set; } = false;

        public DateTime CreatedAt { get; set; } = DateTime.Now;

        public bool IsShown { get; set; } = false;

        // ✅ المستخدم المرتبط لفتح الشات عند الضغط
        public int? RelatedUserId { get; set; }

        [ForeignKey("RelatedUserId")]
        public User RelatedUser { get; set; }

        // ✅ إذا أردت ربط الإشعار بتطابق محدد (اختياري)
        public int? MatchId { get; set; }

        [ForeignKey("MatchId")]
        public Match Match { get; set; }
    }
}
