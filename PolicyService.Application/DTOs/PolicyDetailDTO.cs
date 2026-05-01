namespace PolicyService.Application.DTOs
{
    public class PolicyDetailDTO
    {
        public Guid PolicyId { get; set; }
        public Guid UserId { get; set; }
        public string PolicyType { get; set; } = null!;
        public string Status { get; set; } = null!;
        public decimal TotalPremium { get; set; }
        public decimal PaidAmount { get; set; }
        public decimal RemainingAmount { get; set; }
        public string PremiumFrequency { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

        // Type-specific details
        public CarDetailDTO? CarDetails { get; set; }
        public HomeDetailDTO? HomeDetails { get; set; }
        public HealthDetailDTO? HealthDetails { get; set; }
    }

    public class CarDetailDTO
    {
        public string CarModel { get; set; } = null!;
        public string Color { get; set; } = null!;
        public string VIN { get; set; } = null!;
        public int Year { get; set; }
    }

    public class HomeDetailDTO
    {
        public decimal HouseCost { get; set; }
        public int Floors { get; set; }
        public string Address { get; set; } = null!;
    }

    public class HealthDetailDTO
    {
        public int Age { get; set; }
        public decimal HeightCm { get; set; }
        public decimal WeightKg { get; set; }
        public bool IsSmoker { get; set; }
        public bool HasChronicDisease { get; set; }
        public decimal CoverageAmount { get; set; }
    }

    public class PaymentHistoryDTO
    {
        public Guid PaymentId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = null!;
        public string RazorpayPaymentId { get; set; } = string.Empty;
    }

    public class HomePremiumDTO
    {
        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Range(100000, 500000000, ErrorMessage = "House cost must be between ₹1,00,000 and ₹50,00,00,000")]
        public decimal HouseCost { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.Range(1, 50, ErrorMessage = "Floors must be between 1 and 50")]
        public int Floors { get; set; }

        [System.ComponentModel.DataAnnotations.Required]
        [System.ComponentModel.DataAnnotations.MinLength(10, ErrorMessage = "Please provide a complete address (min 10 characters)")]
        public string Location { get; set; } = null!;

        public bool HasFireSafety { get; set; }
        public bool HasSecuritySystem { get; set; }
    }

    public class CreateHomePolicyDTO
    {
        public decimal HouseCost { get; set; }
        public int Floors { get; set; }
        public string Address { get; set; } = null!;
        public bool HasFireSafety { get; set; }
        public bool HasSecuritySystem { get; set; }
        public PolicyService.Domain.Enums.PremiumFrequency PremiumFrequency { get; set; }
    }
}
