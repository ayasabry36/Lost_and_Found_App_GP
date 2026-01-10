using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GPV1.Models
{
    public class Category
    {
        [Key]
        public int CategoryId { get; set; } // Primary Key

        [Required(ErrorMessage = "Category name is required.")]
        [StringLength(50, ErrorMessage = "Category name cannot exceed 50 characters.")]
        [RegularExpression(@"^[^\s].*", ErrorMessage = "Description cannot start with a space.")]
        public string CatName { get; set; } = string.Empty;

        // Navigation Properties
        [JsonIgnore]
        public ICollection<SubCategory>? SubCategories { get; set; } // New Navigation Property to SubCategories
    }
}
