namespace AdminService.Application.DTOs
{
	public class AdminPolicyFilterDTO
	{
		public string? Status { get; set; }
		public string? PolicyType { get; set; }
		public Guid? UserId { get; set; }
		public DateTime? FromDate { get; set; }
		public DateTime? ToDate { get; set; }
		public int Page { get; set; } = 1;
		public int PageSize { get; set; } = 10;
	}

	public class AdminPolicyListDTO
	{
		public Guid PolicyId { get; set; }
		public Guid UserId { get; set; }
		public string PolicyType { get; set; }
		public string Status { get; set; }
		public decimal TotalPremium { get; set; }
		public decimal PaidAmount { get; set; }
		public decimal RemainingAmount { get; set; }
		public string PremiumFrequency { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? StartDate { get; set; }
		public DateTime? EndDate { get; set; }
	}

	public class AdminPolicyDetailDTO
	{
		public Guid PolicyId { get; set; }
		public Guid UserId { get; set; }
		public string PolicyType { get; set; }
		public string Status { get; set; }
		public decimal TotalPremium { get; set; }
		public decimal PaidAmount { get; set; }
		public decimal RemainingAmount { get; set; }
		public string PremiumFrequency { get; set; }
		public DateTime CreatedAt { get; set; }
		public DateTime? StartDate { get; set; }
		public DateTime? EndDate { get; set; }
		public CarDetailDTO? CarDetails { get; set; }
		public HomeDetailDTO? HomeDetails { get; set; }
		public HealthDetailDTO? HealthDetails { get; set; }
	}

	public class CarDetailDTO
	{
		public string CarModel { get; set; }
		public string Color { get; set; }
		public string VIN { get; set; }
		public int Year { get; set; }
	}

	public class HomeDetailDTO
	{
		public decimal HouseCost { get; set; }
		public int Floors { get; set; }
		public string Address { get; set; }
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

	public class PolicyStatsDTO
	{
		public int TotalPolicies { get; set; }
		public int ActivePolicies { get; set; }
		public int DraftPolicies { get; set; }
		public int ExpiredPolicies { get; set; }
		public int CancelledPolicies { get; set; }
		public decimal TotalPremiumCollected { get; set; }
		public decimal TotalOutstanding { get; set; }
	}

	public class PolicyCancelResponseDTO
	{
		public string Message { get; set; }
	}

	public class PolicyStatusUpdateDTO
	{
		public string Status { get; set; }
	}

	public class PolicyStatusResponseDTO
	{
		public Guid PolicyId { get; set; }
		public string Status { get; set; }
		public string Message { get; set; }
	}
}
