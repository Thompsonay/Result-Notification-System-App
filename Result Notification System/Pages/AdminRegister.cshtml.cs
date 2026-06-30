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
        [BindProperty] public string FullName        { get; set; } = string.Empty;
        [BindProperty] public string Email           { get; set; } = string.Empty;
        [BindProperty] public string StaffId         { get; set; } = string.Empty;
        [BindProperty] public string AdminUnit       { get; set; } = string.Empty;
        [BindProperty] public string Role            { get; set; } = "Admin";
        [BindProperty] public string Password        { get; set; } = string.Empty;
        [BindProperty] public string ConfirmPassword { get; set; } = string.Empty;

        public string? FullNameError        { get; set; }
        public string? EmailError           { get; set; }
        public string? StaffIdError         { get; set; }
        public string? AdminUnitError       { get; set; }
        public string? PasswordError        { get; set; }
        public string? ConfirmPasswordError { get; set; }
        public string? ErrorMessage         { get; set; }
        public string? SuccessMessage       { get; set; }

        public AdminRegisterModel(AppDbContext db, IPasswordHasher<AdminUser> hasher, ILogger<AdminRegisterModel> logger)
        {
            _db = db;
            _hasher = hasher;
            _logger = logger;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostRegisterAsync()
        {
            FullNameError = EmailError = StaffIdError = AdminUnitError =
            PasswordError = ConfirmPasswordError = null;
            ErrorMessage = SuccessMessage = null;

            if (string.IsNullOrWhiteSpace(FullName))
                FullNameError = "Full name is required.";

            if (string.IsNullOrWhiteSpace(Email))
                EmailError = "Email is required.";
            else if (!new EmailAddressAttribute().IsValid(Email))
                EmailError = "Invalid email address.";
            else if (!Email.EndsWith("@mtu.edu.ng", StringComparison.OrdinalIgnoreCase))
                EmailError = "Only @mtu.edu.ng institutional email addresses are allowed.";

            if (string.IsNullOrWhiteSpace(StaffId))
                StaffIdError = "Staff ID is required.";

            if (string.IsNullOrWhiteSpace(AdminUnit))
                AdminUnitError = "Please select your admin unit.";

            if (string.IsNullOrWhiteSpace(Password))
                PasswordError = "Password is required.";
            else if (Password.Length < 8)
                PasswordError = "Password must be at least 8 characters.";

            if (Password != ConfirmPassword)
                ConfirmPasswordError = "Passwords do not match.";

            if (FullNameError != null || EmailError != null || StaffIdError != null ||
                AdminUnitError != null || PasswordError != null || ConfirmPasswordError != null)
                return Page();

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

