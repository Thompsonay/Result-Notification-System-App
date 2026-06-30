using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Result_Notification_System.Pages
{
    public class SenateLoginModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher<SenateUser> _hasher;

        public string? ErrorMessage { get; set; }
        public string? Username { get; set; }

        public SenateLoginModel(AppDbContext db, IPasswordHasher<SenateUser> hasher)
        {
            _db = db;
            _hasher = hasher;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync(string username, string password)
        {
            Username = username;

            if (string.IsNullOrWhiteSpace(username) || string.IsNullOrWhiteSpace(password))
            {
                ErrorMessage = "Please enter your email and password.";
                return Page();
            }

            var senator = await _db.SenateUsers
                .FirstOrDefaultAsync(u => u.Username == username.Trim().ToLower());

            if (senator == null)
            {
                ErrorMessage = "Invalid email or password.";
                return Page();
            }

            var result = _hasher.VerifyHashedPassword(senator, senator.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
            {
                ErrorMessage = "Invalid email or password.";
                return Page();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, senator.Username),
                new Claim(ClaimTypes.NameIdentifier, senator.Id.ToString()),
                new Claim(ClaimTypes.Role, "Senate"),
                new Claim("FullName", senator.FullName),
                new Claim("SenateRole", senator.SenateRole)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return RedirectToPage("/SenateDashboard");
        }
    }
}
