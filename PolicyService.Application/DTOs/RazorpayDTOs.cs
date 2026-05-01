namespace PolicyService.Application.DTOs
{
    /// <summary>Returned to frontend so it can open Razorpay checkout.</summary>
    public class CreateOrderResponseDTO
    {
        public string RazorpayOrderId { get; set; } = string.Empty;
        public decimal Amount { get; set; }          // in INR (not paise)
        public string Currency { get; set; } = "INR";
        public string KeyId { get; set; } = string.Empty;
        public Guid PaymentRecordId { get; set; }    // our internal Payment row ID
    }

    /// <summary>Sent by frontend after Razorpay checkout succeeds.</summary>
    public class VerifyPaymentDTO
    {
        public string RazorpayOrderId { get; set; } = string.Empty;
        public string RazorpayPaymentId { get; set; } = string.Empty;
        public string RazorpaySignature { get; set; } = string.Empty;
        public Guid PaymentRecordId { get; set; }
    }

    /// <summary>Razorpay webhook payload (payment.captured event).</summary>
    public class RazorpayWebhookPayload
    {
        public string Event { get; set; } = string.Empty;
        public RazorpayWebhookPaymentEntity? Payload { get; set; }
    }

    public class RazorpayWebhookPaymentEntity
    {
        public RazorpayWebhookPaymentItem? Payment { get; set; }
    }

    public class RazorpayWebhookPaymentItem
    {
        public RazorpayWebhookPaymentEntity2? Entity { get; set; }
    }

    public class RazorpayWebhookPaymentEntity2
    {
        public string Id { get; set; } = string.Empty;
        public string Order_Id { get; set; } = string.Empty;
        public string Status { get; set; } = string.Empty;
    }
}
