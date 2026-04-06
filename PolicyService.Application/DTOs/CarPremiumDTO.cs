using PolicyService.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace PolicyService.Application.DTOs
{
    public class CarPremiumDTO
    {
        [Required]
        [Range(1, double.MaxValue, ErrorMessage = "CarValue must be greater than 0")]
        public decimal CarValue { get; set; }

        [Required]
        [Range(0, int.MaxValue, ErrorMessage = "CarAge must be 0 or more")]
        public int CarAge { get; set; }

        [Required]
        public FuelType FuelType { get; set; }

        [Required]
        public CityTier CityTier { get; set; }

        [Range(0, 50, ErrorMessage = "NoClaimBonusPercentage must be between 0 and 50")]
        public int NoClaimBonusPercentage { get; set; }

        public bool HasZeroDepCover { get; set; }
    }
}
