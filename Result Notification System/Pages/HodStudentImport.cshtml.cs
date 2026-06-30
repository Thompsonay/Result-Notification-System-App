using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore;
using System.Security.Claims;
using System.Text;

namespace Result_Notification_System.Pages
{
    public class HodStudentImportModel : PageModel
    {
        private readonly AppDbContext _db;
        public HodStudentImportModel(AppDbContext db) => _db = db;

        public ImportResult? LastImport         { get; set; }
        public string?       Session            { get; set; }
        public string?       Level              { get; set; }
        public int           CurrentStudentCount { get; set; }

        public async Task OnGetAsync()
        {
            var dept = User.FindFirst("Department")?.Value ?? string.Empty;
            CurrentStudentCount = string.IsNullOrEmpty(dept)
                ? 0
                : await _db.Students.CountAsync(s => s.Department == dept);
        }

        public async Task<IActionResult> OnPostAsync(string session, string level, IFormFile? csvFile)
        {
            Session = session;
            Level   = level;

            var department = User.FindFirst("Department")?.Value ?? string.Empty;
            var college    = User.FindFirst("Faculty")?.Value    ?? string.Empty;
            int? hodUserId = int.TryParse(
                User.FindFirst(ClaimTypes.NameIdentifier)?.Value, out var hid) ? hid : null;

            if (string.IsNullOrEmpty(department))
            {
                LastImport = Error("Could not determine your department. Please sign in again.");
                return Page();
            }

            if (csvFile == null || csvFile.Length == 0)
            {
                LastImport = Error("Please select a CSV file.");
                return Page();
            }

            if (!csvFile.FileName.EndsWith(".csv", StringComparison.OrdinalIgnoreCase))
            {
                LastImport = Error("Only .csv files are accepted.");
                return Page();
            }

            var result = new ImportResult();
            using var reader = new StreamReader(csvFile.OpenReadStream());

            // Parse header row
            var headerLine = await reader.ReadLineAsync();
            if (string.IsNullOrWhiteSpace(headerLine))
            {
                LastImport = Error("The CSV file is empty.");
                return Page();
            }

            var headers = SplitLine(headerLine)
                          .Select(h => h.Trim().ToLower())
                          .ToArray();

            int iMatric       = IndexOf(headers, "matricnumber");
            int iName         = IndexOf(headers, "fullname");
            int iLevel        = IndexOf(headers, "level");
            int iParentName   = IndexOf(headers, "parentname");
            int iParentEmail  = IndexOf(headers, "parentemail");
            int iParentWA     = IndexOf(headers, "parentwhatsapp");

            if (iMatric < 0 || iName < 0)
            {
                LastImport = Error("CSV must contain at least the columns: MatricNumber, FullName.");
                return Page();
            }

            int rowNum = 1;
            string? line;
            while ((line = await reader.ReadLineAsync()) != null)
            {
                rowNum++;
                if (string.IsNullOrWhiteSpace(line)) continue;

                var cols = SplitLine(line);

                var matric      = Col(cols, iMatric).Trim().ToUpper();
                var fullName    = Col(cols, iName).Trim();
                var rowLevel    = Col(cols, iLevel).Trim();
                var parentName  = Col(cols, iParentName).Trim();
                var parentEmail = Col(cols, iParentEmail).Trim();
                var parentWA    = Col(cols, iParentWA).Trim();

                if (string.IsNullOrEmpty(matric))
                {
                    result.Errors++;
                    result.ErrorMessages.Add($"Row {rowNum}: MatricNumber is empty — skipped.");
                    continue;
                }
                if (string.IsNullOrEmpty(fullName))
                {
                    result.Errors++;
                    result.ErrorMessages.Add($"Row {rowNum}: FullName is empty for {matric} — skipped.");
                    continue;
                }

                // Skip duplicates
                var exists = await _db.Students.AnyAsync(s => s.MatricNumber == matric);
                if (exists) { result.Skipped++; continue; }

                string? channel = (!string.IsNullOrEmpty(parentEmail) && !string.IsNullOrEmpty(parentWA))
                    ? "both"
                    : !string.IsNullOrEmpty(parentEmail) ? "email"
                    : !string.IsNullOrEmpty(parentWA)    ? "whatsapp"
                    : null;

                _db.Students.Add(new Student
                {
                    MatricNumber  = matric,
                    FullName      = fullName,
                    College       = college,
                    Department    = department,
                    Level         = string.IsNullOrEmpty(rowLevel) ? level : rowLevel,
                    ParentName    = NullIfEmpty(parentName),
                    ParentEmail   = NullIfEmpty(parentEmail),
                    ParentWhatsApp = NullIfEmpty(parentWA),
                    ParentChannel = channel,
                    HodUserId     = hodUserId
                });
                result.Saved++;
            }

            if (result.Saved > 0)
                await _db.SaveChangesAsync();

            CurrentStudentCount = await _db.Students.CountAsync(s => s.Department == department);
            LastImport = result;
            return Page();
        }

        public IActionResult OnGetTemplate()
        {
            var csv = new StringBuilder();
            csv.AppendLine("MatricNumber,FullName,Level,ParentName,ParentEmail,ParentWhatsApp");
            csv.AppendLine("CSC/2021/001,John Doe,300,Mr. Doe,mr.doe@gmail.com,+2348012345678");
            csv.AppendLine("CSC/2021/002,Jane Smith,300,Mrs. Smith,mrs.smith@gmail.com,+2348098765432");

            var bytes = Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray();
            return new FileContentResult(bytes, "text/csv;charset=utf-8")
            {
                FileDownloadName = "student_import_template.csv"
            };
        }

        // ── helpers ──────────────────────────────────────────────────────────

        private static ImportResult Error(string msg) =>
            new() { Errors = 1, ErrorMessages = new List<string> { msg } };

        private static string? NullIfEmpty(string s) =>
            string.IsNullOrWhiteSpace(s) ? null : s;

        private static int IndexOf(string[] arr, string key) =>
            Array.IndexOf(arr, key);

        private static string Col(string[] cols, int idx) =>
            idx >= 0 && idx < cols.Length ? cols[idx] : string.Empty;

        private static string[] SplitLine(string line)
        {
            var fields  = new List<string>();
            var current = new StringBuilder();
            bool inQuotes = false;

            foreach (char c in line)
            {
                if (c == '"')        { inQuotes = !inQuotes; }
                else if (c == ',' && !inQuotes) { fields.Add(current.ToString()); current.Clear(); }
                else                 { current.Append(c); }
            }
            fields.Add(current.ToString());
            return fields.ToArray();
        }

        public class ImportResult
        {
            public int Saved   { get; set; }
            public int Skipped { get; set; }
            public int Errors  { get; set; }
            public List<string> ErrorMessages { get; set; } = new();
        }
    }
}
