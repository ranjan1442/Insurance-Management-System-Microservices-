using System.ComponentModel.DataAnnotations;
using PolicyService.Domain.Enums;

namespace PolicyService.Application.DTOs
{
    public class CreateHealthPolicyDTO
    {
        [Required]
        [Range(1, 120, ErrorMessage = "Age must be between 1 and 120")]
        public int Age { get; set; }

        [Required]
        [Range(1, 300, ErrorMessage = "Height must be valid")]
        public decimal HeightCm { get; set; }

        [Required]
        [Range(1, 500, ErrorMessage = "Weight must be valid")]
        public decimal WeightKg { get; set; }

        public bool IsSmoker { get; set; }

        public bool HasChronicDisease { get; set; }

        [Required]
        [Range(1, double.MaxValue, ErrorMessage = "CoverageAmount must be greater than 0")]
        public decimal CoverageAmount { get; set; }

        public PremiumFrequency PremiumFrequency { get; set; }
    }

}
