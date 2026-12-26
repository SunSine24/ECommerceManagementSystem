
using MailKit;
using MailKit.Net.Smtp;
using MimeKit;

namespace ECommerceManagementSystem.Services
{
    public class EmailService : IEmailService
    {
        private readonly IConfiguration _configuration;

        public EmailService(IConfiguration configuration)
        {
            _configuration = configuration;
        }

        public async Task SendEmailAsync(
            string toEmail,
            string subject,
            string message)
        {
            var senderEmail = _configuration["EmailSettings:SenderEmail"]
                ?? throw new InvalidOperationException("SenderEmail is missing.");

            var senderName = _configuration["EmailSettings:SenderName"]
                ?? "ShopEase";

            var userName = _configuration["EmailSettings:UserName"]
                ?? throw new InvalidOperationException("UserName is missing.");

            var appPassword = _configuration["EmailSettings:AppPassword"]
                ?? throw new InvalidOperationException("AppPassword is missing.");

            var smtpServer = _configuration["EmailSettings:SmtpServer"]
                ?? throw new InvalidOperationException("SmtpServer is missing.");

            var portValue = _configuration["EmailSettings:Port"]
                ?? throw new InvalidOperationException("SMTP Port is missing.");

            if (!int.TryParse(portValue, out int port))
            {
                throw new InvalidOperationException("Invalid SMTP Port.");
            }

            var email = new MimeMessage();

            email.From.Add(new MailboxAddress(senderName, senderEmail));
            email.To.Add(MailboxAddress.Parse(toEmail));
            email.Subject = subject;

            email.Body = new TextPart("html")
            {
                Text = message
            };

            using var smtp = new SmtpClient();

            await smtp.ConnectAsync(
                smtpServer,
                port,
                MailKit.Security.SecureSocketOptions.StartTls
            );

            await smtp.AuthenticateAsync(userName, appPassword);

            await smtp.SendAsync(email);

            await smtp.DisconnectAsync(true);
        }
    }
}
