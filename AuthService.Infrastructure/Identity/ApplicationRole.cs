using System;
using Microsoft.AspNetCore.Identity;

namespace AuthService.Infrastructure.Identity
{
	public class ApplicationRole : IdentityRole<Guid>
	{
		public string? Description { get; set; }
	}
}
