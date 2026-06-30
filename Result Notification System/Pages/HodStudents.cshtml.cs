using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;

namespace Result_Notification_System.Pages
{
    public class HodStudentsModel : PageModel
    {
        private readonly AppDbContext _db;
        public HodStudentsModel(AppDbContext db) => _db = db;

        public string DepartmentName { get; set; } = string.Empty;
        public string CollegeName    { get; set; } = string.Empty;
        public string? SaveMessage   { get; set; }
        public bool   SaveSuccess    { get; set; }
        public List<StudentItem> Students { get; set; } = new();

        public async Task OnGetAsync()
        {
            DepartmentName = User.FindFirst("Department")?.Value ?? string.Empty;
            CollegeName    = User.FindFirst("Faculty")?.Value    ?? string.Empty;
            await LoadStudentsAsync();
        }

        public async Task<IActionResult> OnPostEditAsync(
            int studentId, string fullName, string matricNumber,
            string? level, string? parentName, string? parentEmail, string? parentWhatsApp)
        {
            DepartmentName = User.FindFirst("Department")?.Value ?? string.Empty;
            CollegeName    = User.FindFirst("Faculty")?.Value    ?? string.Empty;

            if (string.IsNullOrWhiteSpace(fullName))
            {
                SaveMessage = "Full name cannot be empty.";
                SaveSuccess = false;
                await LoadStudentsAsync();
                return Page();
            }

            var student = await _db.Students
                .FirstOrDefaultAsync(s => s.Id == studentId && s.Department == DepartmentName);

            if (student == null)
            {
                SaveMessage = "Student not found.";
                SaveSuccess = false;
                await LoadStudentsAsync();
                return Page();
            }

            // Check for duplicate matric number (another student)
            if (!string.IsNullOrWhiteSpace(matricNumber))
            {
                var dup = await _db.Students
                    .AnyAsync(s => s.MatricNumber == matricNumber.Trim().ToUpper() && s.Id != studentId);
                if (dup)
                {
                    SaveMessage = $"Matric number {matricNumber} already belongs to another student.";
                    SaveSuccess = false;
                    await LoadStudentsAsync();
                    return Page();
                }
                student.MatricNumber = matricNumber.Trim().ToUpper();
            }

            student.FullName      = fullName.Trim();
            student.Level         = level ?? student.Level;
            student.ParentName    = string.IsNullOrWhiteSpace(parentName)    ? null : parentName.Trim();
            student.ParentEmail   = string.IsNullOrWhiteSpace(parentEmail)   ? null : parentEmail.Trim();
            student.ParentWhatsApp = string.IsNullOrWhiteSpace(parentWhatsApp) ? null : parentWhatsApp.Trim();

            student.ParentChannel =
                (!string.IsNullOrEmpty(student.ParentEmail) && !string.IsNullOrEmpty(student.ParentWhatsApp)) ? "both" :
                !string.IsNullOrEmpty(student.ParentEmail)   ? "email" :
                !string.IsNullOrEmpty(student.ParentWhatsApp) ? "whatsapp" : null;

            await _db.SaveChangesAsync();

            SaveMessage = $"{student.FullName} updated successfully.";
            SaveSuccess = true;
            await LoadStudentsAsync();
            return Page();
        }

        private async Task LoadStudentsAsync()
        {
            if (string.IsNullOrEmpty(DepartmentName)) return;

            Students = await _db.Students
                .Where(s => s.Department == DepartmentName)
                .OrderBy(s => s.Level)
                .ThenBy(s => s.FullName)
                .Select(s => new StudentItem
                {
                    Id             = s.Id,
                    FullName       = s.FullName,
                    MatricNumber   = s.MatricNumber,
                    College        = s.College,
                    Department     = s.Department,
                    Level          = s.Level,
                    ParentName     = s.ParentName,
                    ParentEmail    = s.ParentEmail,
                    ParentWhatsApp = s.ParentWhatsApp,
                    ParentChannel  = s.ParentChannel,
                    ResultCount    = s.Results.Count()
                })
                .ToListAsync();
        }

        public class StudentItem
        {
            public int Id { get; set; }
            public string FullName      { get; set; } = string.Empty;
            public string MatricNumber  { get; set; } = string.Empty;
            public string College       { get; set; } = string.Empty;
            public string Department    { get; set; } = string.Empty;
            public string Level         { get; set; } = string.Empty;
            public string? ParentName   { get; set; }
            public string? ParentEmail  { get; set; }
            public string? ParentWhatsApp { get; set; }
            public string? ParentChannel  { get; set; }
            public int ResultCount { get; set; }
        }
    }
}
