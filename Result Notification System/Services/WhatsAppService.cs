using Microsoft.Extensions.Options;
using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Result_Notification_System.Services
{
    public class TermiiSettings
    {
        public string ApiKey { get; set; } = string.Empty;
        public string DeviceId { get; set; } = string.Empty;
        public string WhatsAppTemplateId { get; set; } = string.Empty;
        public string BaseUrl { get; set; } = "https://api.ng.termii.com";
    }

    /// <summary>
    /// WhatsApp service implementation using Termii's WhatsApp Template API.
    /// WhatsApp Business rules require business-initiated messages (parents never
    /// message first) to use a template pre-approved on the Termii/Meta dashboard —
    /// free-form text is only allowed inside a 24h window after the customer messages first.
    /// </summary>
    public class WhatsAppService : IWhatsAppService
    {
        private readonly HttpClient _http;
        private readonly TermiiSettings _settings;

        public WhatsAppService(HttpClient http, IOptions<TermiiSettings> settings)
        {
            _http = http;
            _settings = settings.Value;

            if (string.IsNullOrWhiteSpace(_settings.ApiKey))
            {
                throw new InvalidOperationException("Termii settings are not configured. Please set Termii:ApiKey in configuration.");
            }

            if (string.IsNullOrWhiteSpace(_settings.DeviceId))
            {
                throw new InvalidOperationException("Termii DeviceId is not configured. Please set Termii:DeviceId in configuration.");
            }

            if (string.IsNullOrWhiteSpace(_settings.WhatsAppTemplateId))
            {
                throw new InvalidOperationException("Termii WhatsAppTemplateId is not configured. Please set Termii:WhatsAppTemplateId in configuration.");
            }
        }

        public async Task SendAsync(string to, Dictionary<string, string> templateData)
        {
            if (string.IsNullOrWhiteSpace(to)) throw new ArgumentException("Destination number is required", nameof(to));

            var payload = new
            {
                api_key = _settings.ApiKey,
                phone_number = NormalizeNumber(to),
                device_id = _settings.DeviceId,
                template_id = _settings.WhatsAppTemplateId,
                data = templateData
            };

            var url = $"{_settings.BaseUrl.TrimEnd('/')}/api/send/template";
            using var response = await _http.PostAsJsonAsync(url, payload);
            var body = await response.Content.ReadAsStringAsync();

            if (!response.IsSuccessStatusCode)
            {
                throw new InvalidOperationException($"Termii WhatsApp send failed ({(int)response.StatusCode}): {body}");
            }

            var result = JsonSerializer.Deserialize<TermiiSendResponse>(body, new JsonSerializerOptions { PropertyNameCaseInsensitive = true });
            if (!string.Equals(result?.Code, "ok", StringComparison.OrdinalIgnoreCase))
            {
                throw new InvalidOperationException($"Termii WhatsApp send failed: {result?.Message ?? body}");
            }
        }

        // Termii expects the destination in international format with no "+" or "whatsapp:" prefix.
        private static string NormalizeNumber(string to)
        {
            var number = to.Trim();
            if (number.StartsWith("whatsapp:", StringComparison.OrdinalIgnoreCase))
                number = number["whatsapp:".Length..];
            return number.TrimStart('+');
        }

        private class TermiiSendResponse
        {
            [JsonPropertyName("code")]
            public string? Code { get; set; }
            [JsonPropertyName("message")]
            public string? Message { get; set; }
        }
    }
}
