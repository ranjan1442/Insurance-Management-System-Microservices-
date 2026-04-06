namespace PolicyService.Domain.Entities
{
    public class HealthPolicy
    {
        public Guid HealthPolicyId { get; set; }
        public Guid PolicyId { get; set; }
        public int Age { get; set; }
        public decimal HeightCm { get; set; }
        public decimal WeightKg { get; set; }
        public bool IsSmoker { get; set; }
        public bool HasChronicDisease { get; set; }
        public decimal CoverageAmount { get; set; }

        // Navigation back to Policy
        public Policy Policy { get; set; } = null!;
    }
}
