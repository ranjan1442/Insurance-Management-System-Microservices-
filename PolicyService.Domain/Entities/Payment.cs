namespace PolicyService.Domain.Entities
{
    public class Payment
    {
        public Guid PaymentId { get; set; }
        public Guid PolicyId { get; set; }
        public decimal Amount { get; set; }
        public DateTime PaymentDate { get; set; }
        public string Status { get; set; } = "Pending";       // Pending | Success | Failed
        public string TransactionId { get; set; } = string.Empty;
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;

        // Navigation
        public Policy Policy { get; set; } = null!;
    }
}
