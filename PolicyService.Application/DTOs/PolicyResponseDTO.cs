using System;
using System.Collections.Generic;
using System.Text;

namespace PolicyService.Application.DTOs
{
	public class PolicyResponseDTO
	{
		public Guid PolicyId { get; set; }
		public Guid UserId { get; set; }
		public string PolicyType { get; set; } = null!;
		public decimal PremiumAmount { get; set; }
		public string PremiumFrequency { get; set; } = null!;
		public string Status { get; set; } = null!;
		public DateTime CreatedAt { get; set; }
	}
}
