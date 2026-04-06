namespace PolicyService.Domain.Entities
{
    public class CarPolicy
    {
        public Guid CarPolicyId { get; set; }
        public Guid PolicyId { get; set; }
        public string CarModel { get; set; } = null!;
        public string Color { get; set; } = null!;
        public string VIN { get; set; } = null!;
        public int Year { get; set; }

        // Navigation back to Policy
        public Policy Policy { get; set; } = null!;
    }
}
