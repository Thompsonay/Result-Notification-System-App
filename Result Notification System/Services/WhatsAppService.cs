using Microsoft.Extensions.Options;
using Twilio;
using Twilio.Rest.Api.V2010.Account;
using Twilio.Types;
using System.Threading.Tasks;

namespace Result_Notification_System.Services
{
    public class TwilioSettings
    {
        public string AccountSid { get; set; } = string.Empty;
        public string AuthToken { get; set; } = string.Empty;
        public string FromNumber { get; set; } = string.Empty; // in format: whatsapp:+1234567890
    }

    /// <summary>
    /// WhatsApp service implementation using Twilio REST API.
    /// </summary>
    public class WhatsAppService : IWhatsAppService
    {
        private readonly TwilioSettings _settings;

        public WhatsAppService(IOptions<TwilioSettings> settings)
        {
            _settings = settings.Value;
            if (string.IsNullOrWhiteSpace(_settings.AccountSid) || string.IsNullOrWhiteSpace(_settings.AuthToken))
            {
                throw new InvalidOperationException("Twilio settings are not configured. Please set Twilio:AccountSid and Twilio:AuthToken in configuration.");
            }

            if (string.IsNullOrWhiteSpace(_settings.FromNumber))
            {
                throw new InvalidOperationException("Twilio FromNumber is not configured. Please set Twilio:FromNumber in configuration.");
            }

            if (!_settings.FromNumber.StartsWith("whatsapp:"))
            {
                _settings.FromNumber = "whatsapp:" + _settings.FromNumber;
            }

            TwilioClient.Init(_settings.AccountSid, _settings.AuthToken);
        }

        public async Task SendAsync(string to, string message)
        {
            if (string.IsNullOrWhiteSpace(to)) throw new ArgumentException("Destination number is required", nameof(to));

            if (!to.StartsWith("whatsapp:")) to = "whatsapp:" + to;

            var msg = await MessageResource.CreateAsync(
                to: new PhoneNumber(to),
                from: new PhoneNumber(_settings.FromNumber),
                body: message
            );
        }
    }
}