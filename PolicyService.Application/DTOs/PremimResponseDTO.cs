using System;
using System.Collections.Generic;
using System.Text;

namespace PolicyService.Application.DTOs
{
	public class PremiumResponseDTO
	{
		public decimal AnnualPremium { get; set; }

		public decimal MonthlyPremium { get; set; }

		public decimal QuarterlyPremium { get; set; }

		public decimal CoverageAmount { get; set; }

		public int PolicyDurationMonths { get; set; }

		public int WaitingPeriodDays { get; set; }

		public string Message { get; set; } = string.Empty;
	}
}
