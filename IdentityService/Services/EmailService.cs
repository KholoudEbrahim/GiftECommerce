using MailKit.Security;
using MimeKit;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;


namespace IdentityService.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;
        private readonly ILogger<EmailService> _logger;
        private readonly IWebHostEnvironment _environment;

        public EmailService(
            IConfiguration configuration,
            ILogger<EmailService> logger,
            IWebHostEnvironment environment)
        {
            _configuration = configuration;
            _logger = logger;
            _environment = environment;
        }

        public async Task SendPasswordResetEmailAsync(string email, string resetCode)
        {
            var settings = _configuration.GetSection("EmailSettings");

            var message = new MimeMessage();
            message.From.Add(new MailboxAddress(settings["FromName"], settings["FromAddress"]));
            message.To.Add(MailboxAddress.Parse(email));
            message.Subject = "Password Reset Code";
            message.Body = new BodyBuilder
            {
                HtmlBody = $"""
                    <h2>Password Reset</h2>
                    <p>Your reset code is:</p>
                    <h1>{resetCode}</h1>
                    <p>This code will expire in 15 minutes.</p>
                """
            }.ToMessageBody();

            using var client = new SmtpClient();

  
            if (_environment.IsDevelopment())
                client.ServerCertificateValidationCallback = (s, c, h, e) => true;

            try
            {
                _logger.LogInformation("Connecting to SMTP server {Server}:{Port}", settings["SmtpServer"], settings["SmtpPort"]);

                await client.ConnectAsync(
                    settings["SmtpServer"],
                    int.Parse(settings["SmtpPort"]!),
                    settings["SmtpPort"] == "465" ? SecureSocketOptions.SslOnConnect : SecureSocketOptions.StartTls
                );

                _logger.LogInformation("Connected to SMTP server, authenticating...");

                await client.AuthenticateAsync(settings["SmtpUsername"], settings["SmtpPassword"]);

                _logger.LogInformation("Authenticated successfully, sending email...");

                await client.SendAsync(message);

                _logger.LogInformation("Email sent to {Email}", email);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Failed to send email to {Email}", email);
                throw;
            }
            finally
            {
                _logger.LogInformation("Disconnecting from SMTP server");
                await client.DisconnectAsync(true);
            }
        }
    }


}