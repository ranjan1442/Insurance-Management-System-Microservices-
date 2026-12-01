namespace PolicyService.Domain.Entities
{
    public class Payment
    {
        public Guid PaymentId { get; set; }
        public Guid PolicyId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = "Pending";       // Pending | Success | Failed
        public string? RazorpayOrderId { get; set; }
        public string? RazorpayPaymentId { get; set; }

        // Navigation
        public Policy Policy { get; set; } = null!;
    }
}
