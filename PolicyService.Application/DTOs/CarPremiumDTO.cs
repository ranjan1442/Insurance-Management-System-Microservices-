using PolicyService.Domain.Enums;
using System.ComponentModel.DataAnnotations;

namespace PolicyService.Application.DTOs
{
    public class CarPremiumDTO
    {
        [Required]
        [Range(50000, 50000000, ErrorMessage = "Car value must be between ₹50,000 and ₹5,00,00,000")]
        public decimal CarValue { get; set; }

        [Required]
        [Range(0, 30, ErrorMessage = "Car age must be between 0 and 30 years")]
        public int CarAge { get; set; }

        [Required]
        public FuelType FuelType { get; set; }

        [Required]
        public CityTier CityTier { get; set; }

        [Range(0, 50, ErrorMessage = "No-claim bonus must be between 0 and 50")]
        public int NoClaimBonusPercentage { get; set; }

        public bool HasZeroDepCover { get; set; }
    }
}
