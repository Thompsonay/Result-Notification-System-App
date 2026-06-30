using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

namespace Result_Notification_System.Pages
{
    public class HodRegisterModel : PageModel
    {
        private readonly AppDbContext _db;
        private readonly IPasswordHasher<HodUser> _hasher;

        [BindProperty] public string  FullName        { get; set; } = string.Empty;
        [BindProperty] public string  Email           { get; set; } = string.Empty;
        [BindProperty] public string  StaffId         { get; set; } = string.Empty;
        [BindProperty] public string? Title           { get; set; }
        [BindProperty] public string  Faculty         { get; set; } = string.Empty;
        [BindProperty] public string  Department      { get; set; } = string.Empty;
        [BindProperty] public string  Password        { get; set; } = string.Empty;
        [BindProperty] public string  ConfirmPassword { get; set; } = string.Empty;

        public string? FullNameError        { get; set; }
        public string? EmailError           { get; set; }
        public string? StaffIdError         { get; set; }
        public string? TitleError           { get; set; }
        public string? FacultyError         { get; set; }
        public string? DepartmentError      { get; set; }
        public string? PasswordError        { get; set; }
        public string? ConfirmPasswordError { get; set; }
        public string? ErrorMessage         { get; set; }
        public string? SuccessMessage       { get; set; }

        public HodRegisterModel(AppDbContext db, IPasswordHasher<HodUser> hasher)
        {
            _db = db;
            _hasher = hasher;
        }

        public void OnGet() { }

        public async Task<IActionResult> OnPostAsync()
        {
            FullNameError = EmailError = StaffIdError = TitleError =
            FacultyError  = DepartmentError = PasswordError = ConfirmPasswordError = null;
            ErrorMessage  = SuccessMessage  = null;

            if (string.IsNullOrWhiteSpace(FullName))
                FullNameError = "Full name is required.";

            if (string.IsNullOrWhiteSpace(Title))
                TitleError = "Please select a title.";

            if (string.IsNullOrWhiteSpace(Email))
                EmailError = "Email is required.";
            else if (!new EmailAddressAttribute().IsValid(Email))
                EmailError = "Invalid email address.";
            else if (!Email.EndsWith("@mtu.edu.ng", StringComparison.OrdinalIgnoreCase))
                EmailError = "Only @mtu.edu.ng institutional email addresses are allowed.";

            if (string.IsNullOrWhiteSpace(StaffId))
                StaffIdError = "Staff ID is required.";

            if (string.IsNullOrWhiteSpace(Faculty))
                FacultyError = "Please select your college.";

            if (string.IsNullOrWhiteSpace(Department))
                DepartmentError = "Please select your department.";

            if (string.IsNullOrWhiteSpace(Password))
                PasswordError = "Password is required.";
            else if (Password.Length < 8)
                PasswordError = "Password must be at least 8 characters.";

            if (Password != ConfirmPassword)
                ConfirmPasswordError = "Passwords do not match.";

            if (FullNameError != null || EmailError != null || StaffIdError != null || TitleError != null ||
                FacultyError != null || DepartmentError != null ||
                PasswordError != null || ConfirmPasswordError != null)
                return Page();

            var normalizedEmail = Email.Trim().ToLower();
            var exists = await _db.HodUsers.AnyAsync(u => u.Username == normalizedEmail);
            if (exists)
            {
                EmailError = "An HOD account with this email already exists.";
                return Page();
            }

            var hod = new HodUser
            {
                Username    = normalizedEmail,
                FullName    = FullName.Trim(),
                StaffId     = StaffId.Trim(),
                Title       = Title,
                HodPosition = string.Empty,
                Faculty     = Faculty,
                Department  = Department,
                CreatedAt   = DateTime.UtcNow
            };
            hod.PasswordHash = _hasher.HashPassword(hod, Password);

            _db.HodUsers.Add(hod);
            await _db.SaveChangesAsync();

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
