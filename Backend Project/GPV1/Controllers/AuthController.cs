using Microsoft.AspNetCore.Mvc;
using GPV1.Models;
using System.IdentityModel.Tokens.Jwt;
using Microsoft.IdentityModel.Tokens;
using System.Text;
using System.Security.Claims;
using BCrypt.Net;// For password hashing
using Microsoft.EntityFrameworkCore;
using GPV1.Services;
using Microsoft.AspNetCore.Identity.Data;
using Microsoft.Extensions.Configuration;

namespace GPV1.Controllers
{
	[ApiController]
    [Route("[controller]")]
    public class AuthController : ControllerBase
	{
        private readonly LostAndFoundContext _context;
        private readonly EmailService _emailService;
        private readonly IConfiguration _configuration;

        public AuthController(LostAndFoundContext context, EmailService emailService, IConfiguration configuration)
        {
            _context = context;
            _emailService = emailService;
            _configuration = configuration;
        }

        #region register_Logic

        // POST: api/Auth/register
      [HttpPost("register")]
        public async Task<IActionResult> RegisterWithImageAsync([FromForm] Models.RegisterRequest request)
        {
            if (!ModelState.IsValid)
                return BadRequest(ModelState);

            var existingUser = await _context.Users.SingleOrDefaultAsync(u => u.Email == request.Email);
            if (existingUser != null)
                return BadRequest("A user with this email already exists.");

            // Save image to wwwroot/uploads/
            string? imageUrl = null;
            if (request.ProfilePicture != null && request.ProfilePicture.Length > 0)
            {
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                if (!Directory.Exists(uploadsFolder))
                    Directory.CreateDirectory(uploadsFolder);

                var uniqueFileName = Guid.NewGuid().ToString() + Path.GetExtension(request.ProfilePicture.FileName);
                var filePath = Path.Combine(uploadsFolder, uniqueFileName);

                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await request.ProfilePicture.CopyToAsync(stream);
                }

                imageUrl = $"/uploads/{uniqueFileName}";
            }

            var hashedPassword = BCrypt.Net.BCrypt.HashPassword(request.Password);

            var user = new User
            {
                Name = request.Name,
                Email = request.Email,
                Phone = request.Phone,
                PasswordHash = hashedPassword,
                ProfilePictureUrl = imageUrl
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "User registered successfully", ImageUrl = imageUrl });
        }


        #endregion

        #region Login_Logic


        // POST: api/Auth/login
        [HttpPost("login")]
        public async Task<IActionResult> LoginAsync([FromBody] Models.LoginRequest request)
        {
            if (string.IsNullOrEmpty(request.Email) || string.IsNullOrEmpty(request.Password))
            {
                return BadRequest("Email and Password are required.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            if (user == null)
            {
                return NotFound(new { Message = "User not found." });
            }

            // Verify the password
            if (!BCrypt.Net.BCrypt.Verify(request.Password, user.PasswordHash))
            {
                return Unauthorized(new { Message = "Invalid password." });
            }

            // Generate JWT token
            var token = GenerateToken(user);

            // Store the user ID in session (optional)
            HttpContext.Session.SetString("UserId", user.UserId.ToString());

            // Return additional user info like profileImageUrl
            return Ok(new
            {
                Message = "You have been logged in successfully.",
                Token = token,
                User = new
                {
                    user.UserId,
                    user.Name,
                    user.Email,
                    user.ProfilePictureUrl 
                }
            });
        }

        //-------------------------------------------------------------


        // Generate JWT Token
        private string GenerateToken(Models.User user)
            {
            var claims = new[]
            {
                new Claim(JwtRegisteredClaimNames.Sub, user.UserId.ToString()),
                new Claim(JwtRegisteredClaimNames.Email, user.Email),
                new Claim(JwtRegisteredClaimNames.Name, user.Name)
            };


            // In AuthController.GenerateToken:
            var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:SecretKey"]));
            var token = new JwtSecurityToken(
                issuer: _configuration["Jwt:Issuer"],
                audience: _configuration["Jwt:Audience"],
                claims: claims,
                expires: DateTime.Now.AddHours(1),
                signingCredentials: new SigningCredentials(key, SecurityAlgorithms.HmacSha256)
            );


            return new JwtSecurityTokenHandler().WriteToken(token);
            }


        #endregion


        #region Reset Password Logic

        [HttpPost("reset-password")]
        public async Task<IActionResult> ResetPasswordAsync([FromBody] Models.ResetPasswordRequest request)
        {

            if (string.IsNullOrEmpty(request.Email))
            {
                return BadRequest("Email is required.");
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email == request.Email);

            if (user == null)
            {
                return NotFound(new { message = "User not found with the provided email." });
            }

            var verificationCode = new Random().Next(100000, 999999).ToString();

            user.ResetCode = verificationCode;
            user.ResetCodeExpiry = DateTime.UtcNow.AddMinutes(15);
            await _context.SaveChangesAsync();

            // Send verification code via email
            _emailService.SendEmail(user.Email, "Password Reset Verification", $"Your verification code is: {verificationCode}", _configuration);

            return Ok(new { Message = "Verification code sent to your Email." });
        }

        [HttpPost("verify-reset-code")]
        public async Task<IActionResult> VerifyResetCodeAsync([FromBody] VerifyResetCodeRequest request)
        {
            var user = await _context.Users.FirstOrDefaultAsync(u =>
                u.Email == request.Email &&
                u.ResetCode == request.verificationCode);

            if (user == null)
            {
                return BadRequest(new { Message = "Invalid verification code." });
            }

            // التحقق من صلاحية الكود
            if (user.ResetCodeExpiry < DateTime.UtcNow)
            {
                return BadRequest(new { Message = "Expired verification code." });
            }

            // مسح الكود بعد التحقق
            // user.ResetCode = null;
            user.ResetCodeExpiry = null;
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Verification successful. You can now reset your password." });
        }


        [HttpPost("update-password")]
        public async Task<IActionResult> UpdatePasswordAsync([FromBody] UpdatePasswordRequest request)
        {
            if (string.IsNullOrEmpty(request.NewPassword) || string.IsNullOrEmpty(request.ConfirmNewPassword))
            {
                return BadRequest(new { success = false, message = "NewPassword and ConfirmNewPassword are required." });
            }

            if (request.NewPassword != request.ConfirmNewPassword)
            {
                return BadRequest(new { success = false, message = "New password and confirm password do not match." });
            }

            if (request.NewPassword.Length < 6)
            {
                return BadRequest(new { success = false, message = "Password must be at least 6 characters long." });
            }

            var user = await _context.Users.FirstOrDefaultAsync(u => u.Email.ToLower() == request.Email.ToLower());

            if (user == null)
            {
                return BadRequest(new { success = false, message = $"User with email '{request.Email}' not found." });
            }

            // **التحقق مما إذا كانت كلمة المرور الجديدة هي نفس القديمة**
            if (BCrypt.Net.BCrypt.Verify(request.NewPassword, user.PasswordHash))
            {
                return BadRequest(new { success = false, message = "New password cannot be the same as the old password." });
            }

            // **تحديث كلمة المرور**
            user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            user.ResetCode = null;
            user.ResetCodeExpiry = null;
            await _context.SaveChangesAsync();

            return Ok(new { success = true, message = "Password updated successfully." });
        }

        #endregion



        ///////////////////

        #region GET Profile
        // GET: api/Auth/profile
        [HttpGet("profile")]
        public async Task<IActionResult> GetProfileAsync()
        {
            // استخراج التوكن من رأس الطلب
            var token = HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

            if (string.IsNullOrEmpty(token))
            {
                return Unauthorized(new { Message = "Token is required." });
            }

            // استخراج بيانات التوكن
            var handler = new JwtSecurityTokenHandler();
            var jsonToken = handler.ReadToken(token) as JwtSecurityToken;

            if (jsonToken == null)
            {
                return Unauthorized(new { Message = "Invalid token." });
            }

            // استخراج UserId من التوكن
            var userIdClaim = jsonToken?.Claims?.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub);
            if (userIdClaim == null)
            {
                return Unauthorized(new { Message = "User ID not found in token." });
            }

            int userId = int.Parse(userIdClaim.Value);

            // البحث عن المستخدم باستخدام UserId
            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);

            if (user == null)
            {
                return NotFound(new { Message = "User not found." });
            }

            // إنشاء البيانات للإرجاع
            var userProfile = new
            {
                Name = user.Name,
                Email = user.Email,
                Phone = user.Phone
            };

            return Ok(userProfile);
        }


        #endregion


        //////////////////

        // Update: api/Auth/profile
        #region Update Profile
        [HttpPut("profile")]
        public async Task<IActionResult> UpdateProfileAsync([FromBody] UpdateProfileRequest request)
        {
            // Extract the token from the request header
            var token = HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

            if (string.IsNullOrEmpty(token))
            {
                return Unauthorized("Token is required.");
            }

            var handler = new JwtSecurityTokenHandler();
            var jsonToken = handler.ReadToken(token) as JwtSecurityToken;

            if (jsonToken == null)
            {
                return Unauthorized("Invalid token.");
            }

            var userIdClaim = jsonToken?.Claims?.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub);
            if (userIdClaim == null)
            {
                return Unauthorized("User ID not found in token.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }


            if (!string.IsNullOrEmpty(request.Name))
            {
                user.Name = request.Name;
            }

            if (!string.IsNullOrEmpty(request.Phone))
            {
                user.Phone = request.Phone;
            }

            // Only update the password if both newPassword and confirmNewPassword are provided
            if (!string.IsNullOrEmpty(request.NewPassword) && !string.IsNullOrEmpty(request.ConfirmNewPassword))
            {
                if (request.NewPassword != request.ConfirmNewPassword)
                {
                    return BadRequest("New password and confirmation do not match.");
                }


                user.PasswordHash = BCrypt.Net.BCrypt.HashPassword(request.NewPassword);
            }
            // If new password fields are empty, we do nothing and keep the old password
            else
            {
                Console.WriteLine("No password update required. Keeping the old password.");
            }

            await _context.SaveChangesAsync();

            var updatedUserProfile = new
            {
                Id = user.UserId,
                Name = user.Name,
                Email = user.Email,
                Phone = user.Phone
            };

            return Ok(new { Message = "Profile updated successfully.", UserProfile = updatedUserProfile });
        }
        /////////////

        // DELETE: api/Auth/profile
        [HttpDelete("profile")]
        public async Task<IActionResult> DeleteProfileAsync()
        {
            // استخراج التوكن من رأس الطلب
            var token = HttpContext.Request.Headers["Authorization"].ToString().Replace("Bearer ", "");

            if (string.IsNullOrEmpty(token))
            {
                return Unauthorized("Token is required.");
            }

            var handler = new JwtSecurityTokenHandler();
            var jsonToken = handler.ReadToken(token) as JwtSecurityToken;

            if (jsonToken == null)
            {
                return Unauthorized("Invalid token.");
            }

            var userIdClaim = jsonToken?.Claims?.FirstOrDefault(c => c.Type == JwtRegisteredClaimNames.Sub);
            if (userIdClaim == null)
            {
                return Unauthorized("User ID not found in token.");
            }

            int userId = int.Parse(userIdClaim.Value);

            var user = await _context.Users.FirstOrDefaultAsync(u => u.UserId == userId);
            if (user == null)
            {
                return NotFound("User not found.");
            }

            _context.Users.Remove(user);
            await _context.SaveChangesAsync();

            return Ok(new { Message = "Profile deleted successfully." });
        }

        #endregion



    }

}
