using System;
using System.Collections.Generic;
using System.Text;

namespace PolicyService.Application.DTOs
{
	using System.ComponentModel.DataAnnotations;
	using PolicyService.Domain.Enums;

	public class CreateCarPolicyDTO
	{
		// Vehicle Details
		[Required] public string CarModel { get; set; } = null!;
		[Required] public string Color { get; set; } = null!;
		[Required] public string VIN { get; set; } = null!;
		[Required] public int Year { get; set; }

		// Risk / Premium Inputs
		[Required] public decimal CarValue { get; set; }
		[Required] public int CarAge { get; set; }
		[Required] public FuelType FuelType { get; set; }
		[Required] public CityTier CityTier { get; set; }
		[Required] public int NoClaimBonusPercentage { get; set; }

		public bool HasZeroDepCover { get; set; }

		// Payment
		[Required] public PremiumFrequency PremiumFrequency { get; set; }
	}
}
