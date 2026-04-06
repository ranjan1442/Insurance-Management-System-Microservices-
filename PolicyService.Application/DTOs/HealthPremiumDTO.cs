using System;
using System.Collections.Generic;
using System.Text;

namespace PolicyService.Application.DTOs
{
	public class HealthPremiumDTO
	{
		public int Age { get; set; }

		public decimal HeightCm { get; set; }   // for BMI
		public decimal WeightKg { get; set; }

		public bool IsSmoker { get; set; }

		public bool HasChronicDisease { get; set; }

		public decimal CoverageAmount { get; set; }  // e.g. 5L, 10L
	}
}
