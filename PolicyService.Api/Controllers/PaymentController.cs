using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyService.Application.DTOs;
using PolicyService.Application.Interfaces;
using System.Security.Claims;
using System.Text;
using System.Text.Json;
using System.Security.Cryptography;

namespace PolicyService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PaymentController : ControllerBase
    {
        private readonly IPolicyService _policyService;
        private readonly IRazorpayService _razorpayService;
        private readonly IConfiguration _config;

        public PaymentController(
            IPolicyService policyService,
            IRazorpayService razorpayService,
            IConfiguration config)
        {
            _policyService  = policyService;
            _razorpayService = razorpayService;
            _config         = config;
        }

        private Guid GetUserId() =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        // ── Step 1: Create Razorpay order ─────────────────────────────────────
        // POST /api/payment/{policyId}/create-order
        [HttpPost("{policyId}/create-order")]
        [Authorize]
        public async Task<IActionResult> CreateOrder(Guid policyId)
        {
            try
            {
                var result = await _razorpayService.CreateOrderAsync(policyId, GetUserId());
                return Ok(new { success = true, data = result });
            }
            catch (KeyNotFoundException ex)         { return NotFound(new { message = ex.Message }); }
            catch (UnauthorizedAccessException)     { return Forbid(); }
            catch (InvalidOperationException ex)    { return BadRequest(new { message = ex.Message }); }
            catch (Exception ex)                    { return StatusCode(500, new { message = ex.Message }); }
        }

        // ── Step 2: Verify signature + activate policy ────────────────────────
        // POST /api/payment/{policyId}/verify
        [HttpPost("{policyId}/verify")]
        [Authorize]
        public async Task<IActionResult> VerifyPayment(Guid policyId, [FromBody] VerifyPaymentDTO dto)
        {
            try
            {
                var result = await _razorpayService.VerifyAndCaptureAsync(dto, GetUserId());
                return Ok(new { success = true, data = result });
            }
            catch (UnauthorizedAccessException ex)  { return Unauthorized(new { message = ex.Message }); }
            catch (KeyNotFoundException ex)         { return NotFound(new { message = ex.Message }); }
            catch (Exception ex)                    { return StatusCode(500, new { message = ex.Message }); }
        }

        // ── Step 3: Razorpay webhook ──────────────────────────────────────────
        // POST /api/payment/webhook
        [HttpPost("webhook")]
        [AllowAnonymous]
        public async Task<IActionResult> Webhook()
        {
            // Read raw body for signature verification
            Request.EnableBuffering();
            using var reader = new StreamReader(Request.Body, Encoding.UTF8, leaveOpen: true);
            var rawBody = await reader.ReadToEndAsync();
            Request.Body.Position = 0;

            // Verify webhook signature if secret is configured
            var webhookSecret = _config["Razorpay:WebhookSecret"];
            if (!string.IsNullOrEmpty(webhookSecret))
            {
                var signature = Request.Headers["X-Razorpay-Signature"].FirstOrDefault();
                if (string.IsNullOrEmpty(signature))
                    return Unauthorized();

                var expected = ComputeHmac(rawBody, webhookSecret);
                if (!string.Equals(expected, signature, StringComparison.OrdinalIgnoreCase))
                    return Unauthorized();
            }

            // Parse and handle payment.captured
            try
            {
                var payload = JsonSerializer.Deserialize<RazorpayWebhookPayload>(rawBody,
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true });

                if (payload?.Event == "payment.captured")
                {
                    var entity = payload.Payload?.Payment?.Entity;
                    if (entity != null)
                        await _razorpayService.HandleWebhookAsync(entity.Order_Id, entity.Id);
                }

                return Ok();
            }
            catch
            {
                return Ok(); // Always return 200 to Razorpay to prevent retries on parse errors
            }
        }

        // ── Legacy: direct pay removed — all payments go through Razorpay ────

        [HttpGet("{policyId}/history")]
        [Authorize]
        public async Task<IActionResult> PaymentHistory(Guid policyId)
            => Ok(await _policyService.GetPaymentHistoryAsync(policyId, GetUserId()));

        private static string ComputeHmac(string data, string secret)
        {
            using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(secret));
            var hash = hmac.ComputeHash(Encoding.UTF8.GetBytes(data));
            return Convert.ToHexString(hash).ToLower();
        }
    }
}
