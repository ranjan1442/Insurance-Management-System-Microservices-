using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace PolicyService.Application.DTOs
{
	public class HealthPremiumDTO
	{
		[Required]
		[Range(18, 80, ErrorMessage = "Age must be between 18 and 80")]
		public int Age { get; set; }

		[Required]
		[Range(50, 250, ErrorMessage = "Height must be between 50 and 250 cm")]
		public decimal HeightCm { get; set; }

		[Required]
		[Range(20, 300, ErrorMessage = "Weight must be between 20 and 300 kg")]
		public decimal WeightKg { get; set; }

		public bool IsSmoker { get; set; }

		public bool HasChronicDisease { get; set; }

		[Required]
		[Range(100000, 50000000, ErrorMessage = "Coverage amount must be between ₹1,00,000 and ₹5,00,00,000")]
		public decimal CoverageAmount { get; set; }
	}
}
