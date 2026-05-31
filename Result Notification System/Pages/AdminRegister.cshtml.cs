using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Result_Notification_System.Pages
{
    public class AdminRegisterModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher<AdminUser> _hasher;
        private readonly ILogger<AdminRegisterModel> _logger;
        // ── Bound form fields ──
        [BindProperty]
        public string FullName { get; set; } = string.Empty;

        [BindProperty]
        public string Email { get; set; } = string.Empty;

        [BindProperty]
        public string Role { get; set; } = "Admin";

        [BindProperty]
        public string Password { get; set; } = string.Empty;

        [BindProperty]
        public string ConfirmPassword { get; set; } = string.Empty;

        // ── Field-level validation messages ──
        public string? FullNameError { get; set; }
        public string? EmailError { get; set; }
        public string? PasswordError { get; set; }
        public string? ConfirmPasswordError { get; set; }

        // ── Page-level messages ──
        public string? ErrorMessage { get; set; }
        public string? SuccessMessage { get; set; }

        public AdminRegisterModel(AppDbContext db, IPasswordHasher<AdminUser> hasher, ILogger<AdminRegisterModel> logger)
        {
            _db = db;
            _hasher = hasher;
            _logger = logger;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostRegisterAsync()
        {
            // Clear previous errors
            FullNameError = EmailError = PasswordError = ConfirmPasswordError = null;
            ErrorMessage = SuccessMessage = null;

            // Server-side validation
            if (string.IsNullOrWhiteSpace(FullName))
            {
                FullNameError = "Full name is required.";
            }

            if (string.IsNullOrWhiteSpace(Email))
            {
                EmailError = "Email is required.";
            }
            else if (!new EmailAddressAttribute().IsValid(Email))
            {
                EmailError = "Invalid email address.";
            }

            if (string.IsNullOrWhiteSpace(Password))
            {
                PasswordError = "Password is required.";
            }
            else if (Password.Length < 8)
            {
                PasswordError = "Password must be at least 8 characters.";
            }

            if (Password != ConfirmPassword)
            {
                ConfirmPasswordError = "Passwords do not match.";
            }

            if (!string.IsNullOrEmpty(FullNameError) || !string.IsNullOrEmpty(EmailError) ||
                !string.IsNullOrEmpty(PasswordError) || !string.IsNullOrEmpty(ConfirmPasswordError))
            {
                return Page();
            }

            // Check if email already exists
            var exists = await _db.AdminUsers.AnyAsync(u => u.Username == Email);
            if (exists)
            {
                EmailError = "An account with this email already exists.";
                return Page();
            }

            // Create new admin user with hashed password
            var admin = new AdminUser
            {
                Username = Email,
                FullName = FullName,
                CreatedAt = DateTime.UtcNow
            };
            admin.PasswordHash = _hasher.HashPassword(admin, Password);

            _db.AdminUsers.Add(admin);
            await _db.SaveChangesAsync();

            _logger.LogInformation("Admin user created: {Email}", Email);

            SuccessMessage = $"Account for {FullName} created successfully. Redirecting...";

            // Sign in the user using cookie auth
            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, admin.Username),
                new Claim(ClaimTypes.NameIdentifier, admin.Id.ToString()),
                new Claim(ClaimTypes.Role, "Admin"),
                new Claim("FullName", admin.FullName)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return RedirectToPage("/AdminDashboard");
        }
    }
}

