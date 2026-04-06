namespace PolicyService.Application.DTOs
{
    public class AdminPolicyListDTO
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
    }

    public class AdminPolicyFilterDTO
    {
        public string? Status { get; set; }       // Active, Draft, Cancelled, Expired
        public string? PolicyType { get; set; }   // Car, Home, Health
        public Guid? UserId { get; set; }
        public DateTime? FromDate { get; set; }
        public DateTime? ToDate { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 10;
    }

    public class PagedResultDTO<T>
    {
        public List<T> Items { get; set; } = new();
        public int TotalCount { get; set; }
        public int Page { get; set; }
        public int PageSize { get; set; }
        public int TotalPages => (int)Math.Ceiling((double)TotalCount / PageSize);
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
}
