namespace PolicyService.Domain.Entities
{
    public class Payment
    {
        public Guid PaymentId { get; set; }
        public Guid PolicyId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = null!;
        public string TransactionId { get; set; } = null!;

        // Navigation
        public Policy Policy { get; set; } = null!;
    }
}
