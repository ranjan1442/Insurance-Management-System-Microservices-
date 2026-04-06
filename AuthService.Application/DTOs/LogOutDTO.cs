using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;

namespace AuthService.Application.DTOs
{
	public class LogOutDTO
	{
		public string ConfirmLogout { get; set; }
		public string RefreshToken { get; set; }
	}
}
