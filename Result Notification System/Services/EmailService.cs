using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;
using Microsoft.Extensions.Options;
using System.Threading.Tasks;
using System.Text.RegularExpressions;
namespace Result_Notification_System.Services
{
    public class SmtpSettings
    {
        public string Host { get; set; } = string.Empty;
        public int Port { get; set; }
        public bool UseSsl { get; set; }
        public string Username { get; set; } = string.Empty;
        public string Password { get; set; } = string.Empty;
        public string FromName { get; set; } = string.Empty;
        public string FromEmail { get; set; } = string.Empty;
    }

    /// <summary>
    /// Email service implementation using MailKit.
    /// </summary>
    public class EmailService : IEmailService
    {
        private readonly SmtpSettings _settings;

        public EmailService(IOptions<SmtpSettings> settings)
        {
            _settings = settings.Value;
        }

        public async Task SendAsync(string to, string subject, string body)
        {
            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(_settings.FromName, _settings.FromEmail));
            message.To.Add(MailboxAddress.Parse(to));
            message.Subject = subject;

            var builder = new BodyBuilder { HtmlBody = body };
            // Provide a plain-text fallback for clients that prefer it
            builder.TextBody = StripHtml(body);
            message.Body = builder.ToMessageBody();

            using var client = new SmtpClient();
            // Choose appropriate SSL/TLS behavior. If UseSsl is true use implicit SSL, otherwise attempt STARTTLS when available.
            var socketOpt = _settings.UseSsl ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTlsWhenAvailable;
            await client.ConnectAsync(_settings.Host, _settings.Port, socketOpt);
            if (!string.IsNullOrEmpty(_settings.Username))
            {
                await client.AuthenticateAsync(_settings.Username, _settings.Password);
            }
            await client.SendAsync(message);
            await client.DisconnectAsync(true);
        }

        private static string StripHtml(string html)
        {
            if (string.IsNullOrWhiteSpace(html)) return string.Empty;
            // remove script/style blocks
            html = Regex.Replace(html, "<script[^>]*>.*?</script>", string.Empty, RegexOptions.Singleline | RegexOptions.IgnoreCase);
            html = Regex.Replace(html, "<style[^>]*>.*?</style>", string.Empty, RegexOptions.Singleline | RegexOptions.IgnoreCase);
            // remove tags
            var text = Regex.Replace(html, "<[^>]+>", string.Empty);
            // decode common entities
            text = text.Replace("&nbsp;", " ").Replace("&amp;", "&").Replace("&lt;", "<").Replace("&gt;", ">");
            // collapse whitespace
            text = Regex.Replace(text, @"\s+", " ").Trim();
            return text;
        }
    }
}