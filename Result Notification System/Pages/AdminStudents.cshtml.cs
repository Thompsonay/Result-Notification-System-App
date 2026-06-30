using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using Result_Notification_System;
using System.Text;

namespace Result_Notification_System.Pages
{
    public class AdminStudentsModel : PageModel
    {
        private readonly AppDbContext _db;

        public AdminStudentsModel(AppDbContext db) => _db = db;

        public List<StudentDto> Students { get; set; } = new();
        public int TotalCount { get; set; }
        public int PageNum { get; set; } = 1;
        public int PageSize { get; set; } = 15;
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
        public string? Search { get; set; }
        public string? Department { get; set; }
        public string? Level { get; set; }

        public ImportResult? LastImport { get; set; }
        public string? SaveMessage { get; set; }
        public bool SaveSuccess { get; set; }

        public class StudentDto
        {
            public int Id { get; set; }
            public string FullName { get; set; } = string.Empty;
            public string MatricNumber { get; set; } = string.Empty;
            public string College { get; set; } = string.Empty;
            public string Department { get; set; } = string.Empty;
            public string Level { get; set; } = string.Empty;
            public string? ParentName { get; set; }
            public string? ParentEmail { get; set; }
            public string? ParentWhatsApp { get; set; }
            public string? ParentChannel { get; set; }
            public bool HasParent { get; set; }
        }

        public class ImportResult
        {
            public int Imported { get; set; }
            public int Updated { get; set; }
            public int Errors { get; set; }
            public List<string> ErrorMessages { get; set; } = new();
        }

        public async Task OnGetAsync(string? search, string? department, string? level, int pageNum = 1)
        {
            await LoadStudentsAsync(search, department, level, pageNum);
        }

        private async Task LoadStudentsAsync(string? search, string? department, string? level, int pageNum)
        {
            Search = search;
            Department = department;
            Level = level;
            PageNum = pageNum;

            var query = _db.Students.AsQueryable();

            if (!string.IsNullOrWhiteSpace(search))
                query = query.Where(s => s.FullName.Contains(search) || s.MatricNumber.Contains(search));

            if (!string.IsNullOrWhiteSpace(department))
                query = query.Where(s => s.Department == department);

            if (!string.IsNullOrWhiteSpace(level))
                query = query.Where(s => s.Level == level);

            TotalCount = await query.CountAsync();

            var rows = await query
                .OrderBy(s => s.FullName)
                .Skip((PageNum - 1) * PageSize)
                .Take(PageSize)
                .ToListAsync();

            Students = rows.Select(s => new StudentDto
            {
                Id = s.Id,
                FullName = s.FullName,
                MatricNumber = s.MatricNumber,
                College = s.College,
                Department = s.Department,
                Level = s.Level,
                ParentName = s.ParentName,
                ParentEmail = s.ParentEmail,
                ParentWhatsApp = s.ParentWhatsApp,
                ParentChannel = s.ParentChannel,
                HasParent = !string.IsNullOrWhiteSpace(s.ParentEmail) || !string.IsNullOrWhiteSpace(s.ParentWhatsApp)
            }).ToList();
        }

        public async Task<IActionResult> OnPostCreateAsync(
            string fullName, string matricNumber, string college, string department, string level,
            string? parentName, string? parentEmail, string? parentWhatsApp, string? parentChannel,
            string? search, string? returnDepartment, string? returnLevel, int returnPage = 1)
        {
            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(matricNumber) ||
                string.IsNullOrWhiteSpace(department) || string.IsNullOrWhiteSpace(level))
            {
                SaveMessage = "Full name, matric number, department and level are required.";
                SaveSuccess = false;
                await LoadStudentsAsync(search, returnDepartment, returnLevel, returnPage);
                return Page();
            }

            var dup = await _db.Students.AnyAsync(s => s.MatricNumber == matricNumber.Trim());
            if (dup)
            {
                SaveMessage = $"A student with matric number {matricNumber} already exists.";
                SaveSuccess = false;
                await LoadStudentsAsync(search, returnDepartment, returnLevel, returnPage);
                return Page();
            }

            _db.Students.Add(new Student
            {
                FullName = fullName.Trim(),
                MatricNumber = matricNumber.Trim(),
                College = college?.Trim() ?? string.Empty,
                Department = department.Trim(),
                Level = level.Trim(),
                ParentName = string.IsNullOrWhiteSpace(parentName) ? null : parentName.Trim(),
                ParentEmail = string.IsNullOrWhiteSpace(parentEmail) ? null : parentEmail.Trim(),
                ParentWhatsApp = string.IsNullOrWhiteSpace(parentWhatsApp) ? null : parentWhatsApp.Trim(),
                ParentChannel = string.IsNullOrWhiteSpace(parentChannel) ? null : parentChannel.Trim()
            });
            await _db.SaveChangesAsync();

            SaveMessage = $"{fullName.Trim()} added successfully.";
            SaveSuccess = true;
            await LoadStudentsAsync(search, returnDepartment, returnLevel, returnPage);
            return Page();
        }

        public async Task<IActionResult> OnPostEditAsync(
            int studentId, string fullName, string matricNumber, string college, string department, string level,
            string? parentName, string? parentEmail, string? parentWhatsApp, string? parentChannel,
            string? search, string? returnDepartment, string? returnLevel, int returnPage = 1)
        {
            var student = await _db.Students.FindAsync(studentId);
            if (student == null)
            {
                SaveMessage = "Student not found.";
                SaveSuccess = false;
                await LoadStudentsAsync(search, returnDepartment, returnLevel, returnPage);
                return Page();
            }

            if (string.IsNullOrWhiteSpace(fullName) || string.IsNullOrWhiteSpace(matricNumber) ||
                string.IsNullOrWhiteSpace(department) || string.IsNullOrWhiteSpace(level))
            {
                SaveMessage = "Full name, matric number, department and level are required.";
                SaveSuccess = false;
                await LoadStudentsAsync(search, returnDepartment, returnLevel, returnPage);
                return Page();
            }

            var dup = await _db.Students.AnyAsync(s => s.MatricNumber == matricNumber.Trim() && s.Id != studentId);
            if (dup)
            {
                SaveMessage = $"Matric number {matricNumber} already belongs to another student.";
                SaveSuccess = false;
                await LoadStudentsAsync(search, returnDepartment, returnLevel, returnPage);
                return Page();
            }

            student.FullName = fullName.Trim();
            student.MatricNumber = matricNumber.Trim();
            student.College = college?.Trim() ?? string.Empty;
            student.Department = department.Trim();
            student.Level = level.Trim();
            student.ParentName = string.IsNullOrWhiteSpace(parentName) ? null : parentName.Trim();
            student.ParentEmail = string.IsNullOrWhiteSpace(parentEmail) ? null : parentEmail.Trim();
            student.ParentWhatsApp = string.IsNullOrWhiteSpace(parentWhatsApp) ? null : parentWhatsApp.Trim();
            student.ParentChannel = string.IsNullOrWhiteSpace(parentChannel) ? null : parentChannel.Trim();

            await _db.SaveChangesAsync();

            SaveMessage = $"{student.FullName} updated successfully.";
            SaveSuccess = true;
            await LoadStudentsAsync(search, returnDepartment, returnLevel, returnPage);
            return Page();
        }

        public async Task<IActionResult> OnPostImportAsync(IFormFile csvFile, string? filterDepartment)
        {
            var result = new ImportResult();

            if (csvFile == null || csvFile.Length == 0)
            {
                result.Errors = 1;
                result.ErrorMessages.Add("No file uploaded.");
                LastImport = result;
                await OnGetAsync(null, null, null);
                return Page();
            }

            using var reader = new StreamReader(csvFile.OpenReadStream());
            var header = await reader.ReadLineAsync();

            int rowNumber = 1;
            while (!reader.EndOfStream)
            {
                rowNumber++;
                var line = await reader.ReadLineAsync();
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = SplitCsvLine(line);
                if (cols.Length < 4)
                {
                    result.Errors++;
                    if (result.ErrorMessages.Count < 10)
                        result.ErrorMessages.Add($"Row {rowNumber}: not enough columns (expected at least 4).");
                    continue;
                }

                var matric = cols[0].Trim();
                var fullName = cols[1].Trim();
                var dept = cols[2].Trim();
                var lvl = cols[3].Trim();

                if (!string.IsNullOrWhiteSpace(filterDepartment) &&
                    !dept.Equals(filterDepartment.Trim(), StringComparison.OrdinalIgnoreCase))
                    continue;

                if (string.IsNullOrWhiteSpace(matric) || string.IsNullOrWhiteSpace(fullName))
                {
                    result.Errors++;
                    if (result.ErrorMessages.Count < 10)
                        result.ErrorMessages.Add($"Row {rowNumber}: MatricNumber and FullName are required.");
                    continue;
                }

                var parentName = cols.Length > 4 ? cols[4].Trim() : null;
                var parentEmail = cols.Length > 5 ? cols[5].Trim() : null;
                var parentWhatsApp = cols.Length > 6 ? cols[6].Trim() : null;

                var existing = await _db.Students.FirstOrDefaultAsync(s => s.MatricNumber == matric);
                if (existing != null)
                {
                    existing.FullName = fullName;
                    existing.Department = dept;
                    existing.Level = lvl;
                    if (!string.IsNullOrWhiteSpace(parentName)) existing.ParentName = parentName;
                    if (!string.IsNullOrWhiteSpace(parentEmail)) existing.ParentEmail = parentEmail;
                    if (!string.IsNullOrWhiteSpace(parentWhatsApp)) existing.ParentWhatsApp = parentWhatsApp;
                    result.Updated++;
                }
                else
                {
                    _db.Students.Add(new Student
                    {
                        MatricNumber = matric,
                        FullName = fullName,
                        Department = dept,
                        Level = lvl,
                        ParentName = string.IsNullOrWhiteSpace(parentName) ? null : parentName,
                        ParentEmail = string.IsNullOrWhiteSpace(parentEmail) ? null : parentEmail,
                        ParentWhatsApp = string.IsNullOrWhiteSpace(parentWhatsApp) ? null : parentWhatsApp,
                    });
                    result.Imported++;
                }
            }

            await _db.SaveChangesAsync();
            LastImport = result;
            await OnGetAsync(null, null, null);
            return Page();
        }

        public IActionResult OnGetTemplate()
        {
            var csv = new StringBuilder();
            csv.AppendLine("MatricNumber,FullName,Department,Level,ParentName,ParentEmail,ParentWhatsApp");
            csv.AppendLine("CSC/2021/001,John Adewale,Computer Science,300,Mrs Adewale,adewale@email.com,+2348012345678");
            csv.AppendLine("ENG/2022/045,Fatima Bello,Electrical Engineering,200,Mr Bello,bello@email.com,+2347098765432");

            var bytes = Encoding.UTF8.GetBytes(csv.ToString());
            return File(bytes, "text/csv", "students_template.csv");
        }

        public async Task<IActionResult> OnPostDeleteAsync(int id)
        {
            var student = await _db.Students.FindAsync(id);
            if (student != null)
            {
                _db.Students.Remove(student);
                await _db.SaveChangesAsync();
            }
            return RedirectToPage();
        }

        private static string[] SplitCsvLine(string line)
        {
            var result = new List<string>();
            bool inQuotes = false;
            var current = new StringBuilder();

            foreach (char c in line)
            {
                if (c == '"') { inQuotes = !inQuotes; }
                else if (c == ',' && !inQuotes) { result.Add(current.ToString()); current.Clear(); }
                else { current.Append(c); }
            }
            result.Add(current.ToString());
            return result.ToArray();
        }
    }
}
