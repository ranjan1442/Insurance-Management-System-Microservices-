using System;
using System.Collections.Generic;
using System.Text;

namespace PolicyService.Application.DTOs
{
	public class UserPolicyResponseDTO
	{
		// Common Policy Info
		public Guid PolicyId { get; set; }

		public string PolicyType { get; set; } = string.Empty;

		public string Status { get; set; } = string.Empty;

		public decimal TotalPremium { get; set; }

		public decimal PaidAmount { get; set; }

		public decimal RemainingAmount { get; set; }

		public string PremiumFrequency { get; set; } = string.Empty;

		public DateTime? StartDate { get; set; }

		public DateTime? EndDate { get; set; }

		//// Specific Policy Details (ONLY ONE will be filled)
		//public CarPolicyDTO? CarPolicy { get; set; }

		//public HealthPolicyDTO? HealthPolicy { get; set; }
	}
}
