using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.AspNetCore.Identity;
using System.Security.Claims;
using Microsoft.EntityFrameworkCore;

namespace Result_Notification_System.Pages
{
    public class AdminLoginModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher<AdminUser> _hasher;

        public AdminLoginModel(AppDbContext db, IPasswordHasher<AdminUser> hasher)
        {
            _db = db;
            _hasher = hasher;
        }

        [BindProperty] public string Username { get; set; } = string.Empty;
        [BindProperty] public string Password { get; set; } = string.Empty;
        public string? ErrorMessage { get; set; }

        public IActionResult OnGet(string? returnUrl)
        {
            if (User.Identity?.IsAuthenticated == true)
                return RedirectToPage("/AdminDashboard");
            return Page();
        }

        public async Task<IActionResult> OnPostAsync(string? returnUrl)
        {
            var user = await _db.AdminUsers.FirstOrDefaultAsync(u => u.Username == Username);
            if (user == null)
            {
                ErrorMessage = "Invalid username or password.";
                return Page();
            }

            var verify = _hasher.VerifyHashedPassword(user, user.PasswordHash, Password);
            if (verify == PasswordVerificationResult.Failed)
            {
                ErrorMessage = "Invalid username or password.";
                return Page();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, user.Username),
                new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                new Claim(ClaimTypes.Role, "Admin"),
                new Claim("FullName", user.FullName)
            };
            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme, new ClaimsPrincipal(identity));

            return LocalRedirect(string.IsNullOrWhiteSpace(returnUrl) ? "/AdminDashboard" : returnUrl);
        }
    }
}
