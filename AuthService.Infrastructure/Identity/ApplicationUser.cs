using System;
using System.Collections.Generic;
using Microsoft.AspNetCore.Identity;
using AuthService.Domain.Entities;

namespace AuthService.Infrastructure.Identity
{
	public class ApplicationUser : IdentityUser<Guid>
	{
		public DateTime CreatedAt { get; set; }
		public bool IsActive { get; set; } = true;
		public string? FullName { get; set; }
		public string? ProfilePhotoUrl { get; set; }
		public string? RefreshToken { get; set; }
		public DateTime? RefreshTokenExpiry { get; set; }

		public ICollection<RefreshToken> RefreshTokens { get; set; } = new List<RefreshToken>();
	}
}
