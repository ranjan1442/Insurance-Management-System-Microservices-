using PolicyService.Domain.Enums;

namespace PolicyService.Domain.Entities
{
    public class Policy
    {
        public Guid PolicyId { get; set; }
        public Guid UserId { get; set; }
        public PolicyType PolicyType { get; set; }
        public decimal PremiumAmount { get; set; }   // installment amount per frequency
       
        public decimal PaidAmount { get; set; } = 0; // cumulative paid so far
        public PremiumFrequency PremiumFrequency { get; set; }
        public PolicyStatus Status { get; set; } = PolicyStatus.Draft;
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        public DateTime? StartDate { get; set; }
        public DateTime? EndDate { get; set; }

		// One-to-One navigations
		public CarPolicy? CarPolicy { get; set; }
        public HomePolicy? HomePolicy { get; set; }
        public HealthPolicy? HealthPolicy { get; set; }

        // One-to-Many
        public ICollection<Payment> Payments { get; set; } = new List<Payment>();
    }
}
