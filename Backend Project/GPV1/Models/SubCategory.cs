using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GPV1.Models
{
    public class SubCategory
    {
        [Key]
        public int SubCategoryId { get; set; } // Primary Key

        [Required(ErrorMessage = "Subcategory name is required.")]
        [StringLength(40, ErrorMessage = "Subcategory name cannot exceed 40 characters.")]
        [RegularExpression(@"^[^\s].*", ErrorMessage = "Description cannot start with a space.")]
        public string SubCatName { get; set; } = string.Empty;


        [Required(ErrorMessage = "Category ID is required.")]
        public int CategoryId { get; set; } // Foreign Key to Category

        // Navigation Properties
        public Category? Category { get; set; }
        [JsonIgnore]
        public ICollection<Item>? Items { get; set; } // Navigation property to Items

        // علاقة مع SubSubCategory
        public ICollection<SubSubCategory> SubSubCategories { get; set; } = new List<SubSubCategory>();


    }
}
