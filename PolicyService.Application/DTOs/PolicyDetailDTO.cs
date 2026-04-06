namespace PolicyService.Application.DTOs
{
    public class PolicyDetailDTO
    {
        public Guid PolicyId { get; set; }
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
        public string TransactionId { get; set; } = null!;
    }

    public class HomePremiumDTO
    {
        public decimal HouseCost { get; set; }
        public int Floors { get; set; }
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
