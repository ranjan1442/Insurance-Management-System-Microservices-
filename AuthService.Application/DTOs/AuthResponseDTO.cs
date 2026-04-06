using System;
using System.Collections.Generic;
using System.Text;

namespace AuthService.Application.DTOs
{
	public class AuthResponseDTO
	{
		public string AccessToken { get; set; }
		public string RefreshToken { get; set; }
		public DateTime Expiry { get; set; }
		public string Email { get; set; }
		public string Role { get; set; }

	}
}
