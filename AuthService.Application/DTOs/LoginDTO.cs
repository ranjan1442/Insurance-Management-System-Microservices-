using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace AuthService.Application.DTOs
{
	public class LoginDTO
	{
		[EmailAddress(ErrorMessage = "Invalid email address format.")]
		public string emailId { get; set; }

		[Required(ErrorMessage = "Password is required.")]
		[StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters.")]
		public string password { get; set; }
	}
}
