using PolicyService.Application.DTOs;

namespace PolicyService.Application.Interfaces
{
    public interface IRazorpayService
    {
        /// <summary>Creates a Razorpay order and a Pending payment record in DB.</summary>
        Task<CreateOrderResponseDTO> CreateOrderAsync(Guid policyId, Guid userId);

        /// <summary>Verifies HMAC signature, marks payment Success, activates policy.</summary>
        Task<PaymentResponseDTO> VerifyAndCaptureAsync(VerifyPaymentDTO dto, Guid userId);

        /// <summary>Handles payment.captured webhook from Razorpay (idempotent).</summary>
        Task HandleWebhookAsync(string razorpayOrderId, string razorpayPaymentId);
    }
}
