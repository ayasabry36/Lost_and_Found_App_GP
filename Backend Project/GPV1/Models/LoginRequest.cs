using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace GPV1.Models
{
    //dto 
    public class LoginRequest
    {
        [Required(ErrorMessage = "Email is required")]
        [EmailAddress(ErrorMessage = "Invalid email format")]
        [MinLength(10, ErrorMessage = "email must be at least 10 characters long")]
        [RegularExpression(@"^[^\s].*", ErrorMessage = "Description cannot start with a space.")]

        public string Email { get; set; } = string.Empty;
        [Required(ErrorMessage = "Password is required")]
        [DataType(DataType.Password)] // This hides the password in UI
        [MinLength(5, ErrorMessage = "Password must be at least 5 characters long")]
        public string Password { get; set; } = string.Empty;

        public string? ProfileImageUrl { get; set; }

    }
}
