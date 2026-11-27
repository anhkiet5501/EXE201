using System;
using System.Net.Http;
using System.Net.Http.Json;
using System.Threading.Tasks;
using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using Mimo.Application.Services;

namespace Mimo.Infrastructure.Core.Mail;

/// <summary>
/// Gửi email. Có MailSettings:BrevoApiKey thì gửi qua API HTTPS của Brevo (dùng được trên Render gói free,
/// nơi cổng SMTP 25/465/587 bị chặn). Không có thì gửi qua SMTP (chạy local).
/// </summary>
public class MailService : IMailService
{
    private const string BrevoUrl = "https://api.brevo.com/v3/smtp/email";
    private const string SenderName = "Mimo";

    private readonly HttpClient _http;
    private readonly string _smtpServer;
    private readonly int _smtpPort;
    private readonly string _sender;
    private readonly string _smtpPassword;
    private readonly string _brevoApiKey;

    public MailService(HttpClient http, IConfiguration configuration)
    {
        _http = http;
        var section = configuration.GetSection("MailSettings");
        _smtpServer = section["Server"] ?? "smtp.gmail.com";
        _smtpPort = int.TryParse(section["Port"], out var port) ? port : 587;
        _sender = section["SenderEmail"] ?? "";
        _smtpPassword = section["Password"] ?? "";
        _brevoApiKey = section["BrevoApiKey"] ?? "";
    }

    public bool IsConfigured() =>
        !string.IsNullOrWhiteSpace(_sender) &&
        (!string.IsNullOrWhiteSpace(_brevoApiKey) || !string.IsNullOrWhiteSpace(_smtpPassword));

    public Task SendEmailAsync(string email, string subject, string message) =>
        string.IsNullOrWhiteSpace(_brevoApiKey)
            ? SendViaSmtpAsync(email, subject, message)
            : SendViaBrevoAsync(email, subject, message);

    private async Task SendViaBrevoAsync(string email, string subject, string html)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, BrevoUrl)
        {
            Content = JsonContent.Create(new
            {
                sender = new { name = SenderName, email = _sender },
                to = new[] { new { email } },
                subject,
                htmlContent = html
            })
        };
        request.Headers.Add("api-key", _brevoApiKey);

        using var response = await _http.SendAsync(request);
        if (!response.IsSuccessStatusCode)
        {
            var body = await response.Content.ReadAsStringAsync();
            throw new InvalidOperationException($"Brevo trả lỗi {(int)response.StatusCode}: {body}");
        }
    }

    private async Task SendViaSmtpAsync(string email, string subject, string html)
    {
        var mimeMessage = new MimeMessage();
        mimeMessage.From.Add(new MailboxAddress(SenderName, _sender));
        mimeMessage.To.Add(MailboxAddress.Parse(email));
        mimeMessage.Subject = subject;
        mimeMessage.Body = new BodyBuilder { HtmlBody = html }.ToMessageBody();

        // Timeout ngắn: tránh treo request khi cổng SMTP bị chặn
        using var client = new SmtpClient { Timeout = 15000 };
        var secureSocketOption = _smtpPort == 465 ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls;

        await client.ConnectAsync(_smtpServer, _smtpPort, secureSocketOption);
        if (!string.IsNullOrEmpty(_smtpPassword))
        {
            await client.AuthenticateAsync(_sender, _smtpPassword);
        }
        await client.SendAsync(mimeMessage);
        await client.DisconnectAsync(true);
    }
}
