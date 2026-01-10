using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using System.Text.Json.Serialization;

namespace GPV1.Models
{
    public class User
    {
        [Key]
        public int UserId { get; set; } // Primary Key

        [Required(ErrorMessage = "Name is required.")]
        [StringLength(40, ErrorMessage = "Name cannot exceed 40 characters.")]
        [RegularExpression(@"^[^\s].*", ErrorMessage = "Description cannot start with a space.")]

        public string Name { get; set; } = "";

        [Required(ErrorMessage = "Email is required.")]
        [EmailAddress(ErrorMessage = "Invalid email format.")]
        [RegularExpression(@"^[^\s].*", ErrorMessage = "Description cannot start with a space.")]

        public string Email { get; set; } = string.Empty;

        [Required(ErrorMessage = "Phone number is required.")]
        [Phone(ErrorMessage = "Invalid phone number.")]
        [StringLength(15, ErrorMessage = "Phone number cannot exceed 15 characters.")]
        public string Phone { get; set; } = string.Empty;

        [NotMapped]// in db 
        [JsonIgnore]//To hide sensitive or irrelevant data from API responses
        [DataType(DataType.Password)] // This hides the password in UI
        [Required(ErrorMessage = "Password is required.")]
        [StringLength(30, MinimumLength = 6, ErrorMessage = "Password must be between 6 and 30 characters.")]
        [RegularExpression("^(?=.*[a-z])(?=.*[A-Z])(?=.*\\d)(?=.*[@$!%*?&])[A-Za-z\\d@$!%*?&]{6,30}$",
         ErrorMessage = "Password must have at least one uppercase letter, one lowercase letter, one number, and one special character.")]
        public string Password { get; set; } = string.Empty;

        [ScaffoldColumn(false)]
        [Required]
        public string PasswordHash { get; set; } = string.Empty;

        public string? ProfilePictureUrl { get; set; } // add this

        // Navigation Properties
        public ICollection<Item>? Items { get; set; }
        public ICollection<Notification>? Notifications { get; set; }
        public ICollection<Message>? SentMessages { get; set; }
        public ICollection<Message>? ReceivedMessages { get; set; }

        public ICollection<Marker> Markers { get; set; } = new List<Marker>();
        public DateTime? ResetCodeExpiry { get; set; }

        public string? ResetCode { get; set; }
        public DateTime ExpiryDate { get; internal set; }




    }





}
