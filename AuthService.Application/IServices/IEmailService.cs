using System;
using System.Collections.Generic;
using System.Text;

namespace AuthService.Application.IServices
{
	public interface IEmailService
	{
		Task SendEmailAsync(string to, string subject, string body);
		Task SendOtpEmailAsync(string to, string otp);
		Task SendWelcomeEmailAsync(string to, string fullName);
	}
}
