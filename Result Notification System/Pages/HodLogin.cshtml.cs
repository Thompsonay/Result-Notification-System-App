using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;

namespace Result_Notification_System.Pages
{
    public class HodLoginModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher<HodUser> _hasher;

        public string? ErrorMessage { get; set; }
        public string? Username { get; set; }

        public HodLoginModel(AppDbContext db, IPasswordHasher<HodUser> hasher)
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

            var hod = await _db.HodUsers
                .FirstOrDefaultAsync(u => u.Username == username.Trim().ToLower());

            if (hod == null)
            {
                ErrorMessage = "Invalid email or password.";
                return Page();
            }

            var result = _hasher.VerifyHashedPassword(hod, hod.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
            {
                ErrorMessage = "Invalid email or password.";
                return Page();
            }

            var claims = new List<Claim>
            {
                new Claim(ClaimTypes.Name, hod.Username),
                new Claim(ClaimTypes.NameIdentifier, hod.Id.ToString()),
                new Claim(ClaimTypes.Role, "HOD"),
                new Claim("FullName", hod.FullName),
                new Claim("Department", hod.Department),
                new Claim("Faculty", hod.Faculty)
            };

            var identity = new ClaimsIdentity(claims, CookieAuthenticationDefaults.AuthenticationScheme);
            await HttpContext.SignInAsync(CookieAuthenticationDefaults.AuthenticationScheme,
                new ClaimsPrincipal(identity));

            return RedirectToPage("/HodDashboard");
        }
    }
}
