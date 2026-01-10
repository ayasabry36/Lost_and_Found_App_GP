
using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GPV1.Models
{
    public class Item
    {
        [Key]
        public int ItemId { get; set; } // Primary Key

        public string? PhotoURL { get; set; } = string.Empty;


        [Required(ErrorMessage = "Status is required.")]
        [RegularExpression("Lost|Found|Resolved", ErrorMessage = "Status must be Lost, Found, or Resolved.")]
        public string Status { get; set; } = "Lost";

        [Required(ErrorMessage = "Upload date is required.")]
        [DataType(DataType.DateTime)]
        public DateTime UploadDate { get; set; }

        // إذا كانت الحالة Lost: يجب إدخال هذين الحقلين.
        [Display(Name = "Start Date and Time (for Lost items)")]
        [DataType(DataType.DateTime)]
        public DateTime? LostStartDateTime { get; set; }

        [Display(Name = "End Date and Time (for Lost items)")]
        [DataType(DataType.DateTime)]
        public DateTime? LostEndDateTime { get; set; }

        // إذا كانت الحالة Found: يجب إدخال هذا الحقل فقط.
        [Display(Name = "Found Date and Time")]
        [DataType(DataType.DateTime)]
        public DateTime? FoundDateTime { get; set; }

  
        [Required(ErrorMessage = "Color is required.")]
        public string Color { get; set; } = string.Empty;

        // العلاقات
        public int? SubCategoryId { get; set; }
        public SubCategory? SubCategory { get; set; }

        public int? UserId { get; set; }
        public User? User { get; set; }

        public int? SubSubCategoryId { get; set; }
        public SubSubCategory? SubSubCategory { get; set; }

        public int? CategoryId { get; set; }

        [Required(ErrorMessage = "Description is required.")]
        public string CustomDescription { get; set; }


        public string? CategoryName { get; set; }
        public string? SubCategoryName { get; set; }
        public string? SubSubCategoryName { get; set; }


        public string? CustomColor { get; set; }
      
        public string? CustomSubSubCategory { get; set; }

        // ✅ إضافة العمود الجديد للوصف النهائي
     
        public string? FinalDescription { get; set; }

        public ICollection<Marker> Markers { get; set; } = new List<Marker>();

        
        //[JsonConverter(typeof(JsonStringEnumConverter))]  // ✅ Ensures proper JSON serialization
        //public enum ItemColor
        //{
        //    Red, Blue, Green, Yellow, Black, White,
        //    Orange, Purple, Pink, Brown, Gray, Cyan, Magenta,
        //    LightRed, LightBlue, LightGreen, LightYellow, LightGray, LightCyan, LightMagenta, LightPink,
        //    DarkRed, DarkBlue, DarkGreen, DarkYellow, DarkGray, DarkCyan, DarkMagenta, DarkBrown,
        //    Silver, Gold, Bronze,
        //    PastelRed, PastelBlue, PastelGreen, PastelYellow, PastelPurple, PastelPink,
        //    Olive, Teal, Maroon, Navy, Coral, Indigo, Turquoise,
        //    Sand, Beige, Khaki, Copper,
        //    NeonRed, NeonBlue, NeonGreen, NeonYellow, NeonPink, NeonOrange
        //}

        // تحقق من صحة الإدخالات بناءً على الحالة
        public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
        {
            if (Status == "Lost")
            {
                if (!LostStartDateTime.HasValue || !LostEndDateTime.HasValue)
                {
                    yield return new ValidationResult("Both start and end dates are required for lost items.", new[] { nameof(LostStartDateTime), nameof(LostEndDateTime) });
                }
                else if (LostEndDateTime <= LostStartDateTime)
                {
                    yield return new ValidationResult("End date must be after start date.", new[] { nameof(LostEndDateTime) });
                }
            }

            if (Status == "Found" && !FoundDateTime.HasValue)
            {
                yield return new ValidationResult("Found date is required when status is Found.", new[] { nameof(FoundDateTime) });
            }
        }
    }
}



