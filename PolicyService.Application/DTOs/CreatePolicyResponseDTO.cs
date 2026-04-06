using System;
using System.Collections.Generic;
using System.Text;

namespace PolicyService.Application.DTOs
{
	public class CreatePolicyResponseDTO
	{
		public Guid PolicyId { get; set; }
		public decimal AnnualPremium { get; set; }
		public string Status { get; set; } = null!;
		public string Message { get; set; } = null!;
	}
}
