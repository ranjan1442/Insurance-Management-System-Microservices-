using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Configuration;
using PolicyService.Application.DTOs;
using PolicyService.Application.Interfaces;
using PolicyService.Domain.Entities;
using PolicyService.Domain.Enums;
using PolicyService.Domain.IRepositories;
using Razorpay.Api;
using PaymentEntity = PolicyService.Domain.Entities.Payment;

namespace PolicyService.Application.Services
{
    public class RazorpayService : IRazorpayService
    {
        private readonly IPolicyRepository _repo;
        private readonly string _keyId;
        private readonly string _keySecret;

        public RazorpayService(IPolicyRepository repo, IConfiguration config)
        {
            _repo      = repo;
            _keyId     = config["Razorpay:KeyId"]!;
            _keySecret = config["Razorpay:KeySecret"]!;
        }

        // ── Step 1: Create Razorpay order + Pending payment record ───────────

        public async Task<CreateOrderResponseDTO> CreateOrderAsync(Guid policyId, Guid userId)
        {
            var policy = await _repo.GetByIdAsync(policyId)
                ?? throw new KeyNotFoundException("Policy not found");

            if (policy.UserId != userId)
                throw new UnauthorizedAccessException("Not authorised");

            if (policy.Status == PolicyStatus.Cancelled)
                throw new InvalidOperationException("Cannot pay for a cancelled policy");

            var remaining = policy.PremiumAmount - policy.PaidAmount;
            if (remaining <= 0)
                throw new InvalidOperationException("Policy is already fully paid");

            var installment = GetInstallmentAmount(policy.PremiumAmount, policy.PremiumFrequency);
            var amountToPay = Math.Min(installment, remaining);

            // Create Razorpay order (amount in paise)
            var client = new RazorpayClient(_keyId, _keySecret);
            var options = new Dictionary<string, object>
            {
                { "amount",   (int)(amountToPay * 100) },
                { "currency", "INR" },
                { "receipt",  $"pol_{policyId.ToString("N")[..8]}_{Guid.NewGuid().ToString("N")[..8]}" },
                { "payment_capture", 1 }
            };

            var order = client.Order.Create(options);
            var razorpayOrderId = order["id"].ToString()!;

            // Persist a Pending payment record
            var payment = new PaymentEntity
            {
                PaymentId         = Guid.NewGuid(),
                PolicyId          = policyId,
                Amount            = amountToPay,
                PaymentDate       = DateTime.UtcNow,
                Status            = "Pending",
                RazorpayOrderId   = razorpayOrderId,
                RazorpayPaymentId = string.Empty
            };

            await _repo.AddPaymentAsync(payment);
            await _repo.SaveChangesAsync();

            return new CreateOrderResponseDTO
            {
                RazorpayOrderId = razorpayOrderId,
                Amount          = amountToPay,
                Currency        = "INR",
                KeyId           = _keyId,
                PaymentRecordId = payment.PaymentId
            };
        }





        // ── Step 2: Verify signature + activate policy ────────────────────────

        public async Task<PaymentResponseDTO> VerifyAndCaptureAsync(VerifyPaymentDTO dto, Guid userId)
        {
            // 1. Verify HMAC-SHA256 signature — never trust frontend
            var expectedSignature = ComputeHmac(
                $"{dto.RazorpayOrderId}|{dto.RazorpayPaymentId}", _keySecret);

            if (!string.Equals(expectedSignature, dto.RazorpaySignature, StringComparison.OrdinalIgnoreCase))
                throw new UnauthorizedAccessException("Payment signature verification failed");

            // 2. Load our pending payment record
            var payment = await _repo.GetPaymentByIdAsync(dto.PaymentRecordId)
                ?? throw new KeyNotFoundException("Payment record not found");

            if (payment.Status == "Success")
                return await BuildResponseAsync(payment.PolicyId); // idempotent

            // 3. Load policy
            var policy = await _repo.GetByIdAsync(payment.PolicyId)
                ?? throw new KeyNotFoundException("Policy not found");

            if (policy.UserId != userId)
                throw new UnauthorizedAccessException("Not authorised");

            // 4. Mark payment Success
            payment.Status            = "Success";
            payment.RazorpayPaymentId = dto.RazorpayPaymentId;
            payment.PaymentDate       = DateTime.UtcNow;

            // 5. Update policy
            policy.PaidAmount += payment.Amount;

            if (policy.Status == PolicyStatus.Draft || policy.Status == PolicyStatus.PendingPayment)
            {
                policy.Status = PolicyStatus.Active;
                if (policy.StartDate == null)
                {
                    policy.StartDate = DateTime.UtcNow;
                    policy.EndDate   = DateTime.UtcNow.AddYears(1);
                }
            }

            // Check if next installment is already due
            var newRemaining = policy.PremiumAmount - policy.PaidAmount;
            if (newRemaining > 0 && policy.Status == PolicyStatus.Active)
            {
                var nextDue = CalculateNextDueDate(
                    policy.StartDate!.Value, policy.PaidAmount,
                    policy.PremiumAmount, policy.PremiumFrequency);

                if (DateTime.UtcNow.Date >= nextDue.Date)
                    policy.Status = PolicyStatus.PendingPayment;
            }

            await _repo.UpdateAsync(policy);
            await _repo.SaveChangesAsync();

            return new PaymentResponseDTO
            {
                PolicyId        = policy.PolicyId,
                PaidThisTime    = payment.Amount,
                TotalPaid       = policy.PaidAmount,
                RemainingAmount = policy.PremiumAmount - policy.PaidAmount,
                PolicyStatus    = policy.Status.ToString(),
                Message         = policy.PremiumAmount - policy.PaidAmount <= 0
                    ? "Payment successful. Policy is fully paid!"
                    : "Payment successful. Next installment is due later."
            };
        }





        // ── Step 3: Webhook (payment.captured) ───────────────────────────────

        public async Task HandleWebhookAsync(string razorpayOrderId, string razorpayPaymentId)
        {
            var payment = await _repo.GetPaymentByRazorpayOrderIdAsync(razorpayOrderId);
            if (payment == null || payment.Status == "Success") return; // already handled

            var policy = await _repo.GetByIdAsync(payment.PolicyId);
            if (policy == null) return;

            payment.Status            = "Success";
            payment.RazorpayPaymentId = razorpayPaymentId;
            payment.PaymentDate       = DateTime.UtcNow;

            policy.PaidAmount += payment.Amount;

            if (policy.Status == PolicyStatus.Draft || policy.Status == PolicyStatus.PendingPayment)
            {
                policy.Status = PolicyStatus.Active;
                if (policy.StartDate == null)
                {
                    policy.StartDate = DateTime.UtcNow;
                    policy.EndDate   = DateTime.UtcNow.AddYears(1);
                }
            }

            await _repo.UpdateAsync(policy);
            await _repo.SaveChangesAsync();
        }

        // ── Helpers ───────────────────────────────────────────────────────────

        private static string ComputeHmac(string data, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            return Convert.ToHexString(hash).ToLower();
        }

        private static decimal GetInstallmentAmount(decimal total, PremiumFrequency freq) =>
            freq switch
            {
                PremiumFrequency.Monthly   => Math.Round(total / 12, 2),
                PremiumFrequency.Quarterly => Math.Round(total / 4, 2),
                PremiumFrequency.Yearly    => total,
                _ => total
            };

        private static DateTime CalculateNextDueDate(DateTime start, decimal paid, decimal total, PremiumFrequency freq)
        {
            var inst = GetInstallmentAmount(total, freq);
            if (inst <= 0) return DateTime.MaxValue;
            var installmentsPaid = (int)Math.Floor(paid / inst);
            return freq switch
            {
                PremiumFrequency.Monthly   => start.AddMonths(installmentsPaid),
                PremiumFrequency.Quarterly => start.AddMonths(installmentsPaid * 3),
                PremiumFrequency.Yearly    => start.AddYears(installmentsPaid),
                _ => DateTime.MaxValue
            };
        }

        private async Task<PaymentResponseDTO> BuildResponseAsync(Guid policyId)
        {
            var policy = await _repo.GetByIdAsync(policyId)
                ?? throw new KeyNotFoundException("Policy not found");
            return new PaymentResponseDTO
            {
                PolicyId        = policy.PolicyId,
                PaidThisTime    = 0,
                TotalPaid       = policy.PaidAmount,
                RemainingAmount = policy.PremiumAmount - policy.PaidAmount,
                PolicyStatus    = policy.Status.ToString(),
                Message         = "Payment already recorded."
            };
        }
    }
}
