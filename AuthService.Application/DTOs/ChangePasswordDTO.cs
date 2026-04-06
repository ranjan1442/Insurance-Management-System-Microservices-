using System;
using System.Collections.Generic;
using System.Text;

namespace AuthService.Application.DTOs
{
	public class ChangePasswordDTO
	{
		public string oldpassword { get; set; }
		public string newpassword { get; set; }
	}
}
