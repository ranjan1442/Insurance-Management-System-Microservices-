using System;
using System.Collections.Generic;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Domain.Entities
{
	[Index(nameof(Email), Name = "Index_Email_Unique", IsUnique = true)]
	public class User
	{
		public Guid Id { get; set; }
		public string? UserName { get; set; } = null!;
		public string? Email { get; set; } = null!;
		public bool IsEmailConfirmed { get; set; }
		public bool IsActive { get; set; }
		public string? PhoneNumber { get; set; }
		public string? FullName { get; set; }
		public string? ProfilePhotoUrl { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? LastLoginAt { get; set; }
		public string? RefreshToken { get; set; }
		public DateTime? RefreshTokenExpiry { get; set; }
		public string? MfaOtp { get; set; }
		public DateTime? MfaOtpExpiry { get; set; }
	}
}
