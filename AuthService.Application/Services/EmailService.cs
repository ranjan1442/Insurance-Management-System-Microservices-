using MailKit.Net.Smtp;
using MailKit.Security;
using Microsoft.Extensions.Configuration;
using MimeKit;
using AuthService.Application.IServices;

namespace AuthService.Infrastructure.Services;

public class EmailService : IEmailService
{
	private readonly IConfiguration _config;

	public EmailService(IConfiguration config) => _config = config;

	public async Task SendEmailAsync(string to, string subject, string body)
	{
		var message = new MimeMessage();
		message.From.Add(MailboxAddress.Parse(_config["Email:From"]));
		message.To.Add(MailboxAddress.Parse(to));
		message.Subject = subject;
		message.Body = new TextPart("html") { Text = body };

		using var smtp = new SmtpClient();
		await smtp.ConnectAsync(_config["Email:Host"], int.Parse(_config["Email:Port"]!), SecureSocketOptions.StartTls);
		await smtp.AuthenticateAsync(_config["Email:Username"], _config["Email:Password"]);
		await smtp.SendAsync(message);
		await smtp.DisconnectAsync(true);
	}

	public async Task SendOtpEmailAsync(string to, string otp)
	{
		var body = $"""
            <h2>Your OTP Code</h2>
            <p>Your one-time password is: <strong style="font-size:24px">{otp}</strong></p>
            <p>This OTP expires in 5 minutes.</p>
            """;
		await SendEmailAsync(to, "Your OTP Code - Secure Insurance", body);
	}


	public async Task SendWelcomeEmailAsync(string to, string fullName)
	{
		var body = $"""
        <div style="font-family: Arial, sans-serif; line-height:1.6; color:#333">
            
            <h2>Welcome to SecureLife Insurance, {fullName}! 🎉</h2>
            
            <p>We're glad to have you with us.</p>
            
            <p>
                Your account has been successfully created. You can now explore our insurance plans 
                and manage your policies easily.
            </p>

            <p>
                If you need any assistance, feel free to reach out to our support team.
            </p>

            <br/>

            <p><strong>Stay secure, stay protected.</strong></p>

            <p>— Team SecureLife Insurance</p>

            <hr/>

            <p style="font-size:12px; color:gray;">
                This is an automated email. Please do not reply.
            </p>
        </div>
        """;

		await SendEmailAsync(to, "Welcome to SecureLife Insurance ", body);
	}




}
