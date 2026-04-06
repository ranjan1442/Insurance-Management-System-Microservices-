namespace PolicyService.Domain.Entities
{
    public class HomePolicy
    {
        public Guid HomePolicyId { get; set; }
        public Guid PolicyId { get; set; }
        public decimal HouseCost { get; set; }
        public int Floors { get; set; }
        public string Address { get; set; } = null!;

        // Navigation back to Policy
        public Policy Policy { get; set; } = null!;
    }
}
