using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GPV1.Models
{
    //DTO
    public class RegisterRequest
    {
        [Required(ErrorMessage = "Name is required")]
        public string Name { get; set; } = string.Empty;

        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [StringLength(40, ErrorMessage = "Email cannot exceed 40 characters.")]
        [RegularExpression(@"^[^\s].*", ErrorMessage = "Description cannot start with a space.")]

        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required")]
        [Phone(ErrorMessage = "Invalid phone number format")]
        [StringLength(15, ErrorMessage = "Phone number cannot exceed 15 characters.")]
        public string Phone { get; set; } = string.Empty;

        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)] // This hides the password in UI
        [MinLength(5, ErrorMessage = "Password must be at least 5 characters long")]
        public string Password { get; set; } = string.Empty;

        public IFormFile? ProfilePicture { get; set; }


    }
}
