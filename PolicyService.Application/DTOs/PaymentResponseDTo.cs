using System;
using System.Collections.Generic;
using System.Text;

namespace PolicyService.Application.DTOs
{
	public class PaymentResponseDTO
	{
		public Guid PolicyId { get; set; }
		public decimal PaidThisTime { get; set; }
		public decimal TotalPaid { get; set; }
		public decimal RemainingAmount { get; set; }
		public string PolicyStatus { get; set; } = null!;
		public string Message { get; set; } = null!;
	}
}
