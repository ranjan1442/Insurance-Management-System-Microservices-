using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyService.Application.DTOs;
using PolicyService.Application.Interfaces;
using System.Security.Claims;

namespace PolicyService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PolicyController : ControllerBase
    {
        private readonly IPolicyService _policyService;

        public PolicyController(IPolicyService policyService)
        {
            _policyService = policyService;
        }

        private Guid GetUserId() =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost("health")]
        public async Task<IActionResult> CreateHealthPolicy([FromBody] CreateHealthPolicyDTO dto)
            => Ok(await _policyService.CreateHealthPolicyAsync(dto, GetUserId()));

        [HttpPost("car")]
        public async Task<IActionResult> CreateCarPolicy([FromBody] CreateCarPolicyDTO dto)
            => Ok(await _policyService.CreateCarPolicyAsync(dto, GetUserId()));

        [HttpPost("home")]
        public async Task<IActionResult> CreateHomePolicy([FromBody] CreateHomePolicyDTO dto)
            => Ok(await _policyService.CreateHomePolicyAsync(dto, GetUserId()));

        [HttpGet("my-policies")]
        public async Task<IActionResult> MyPolicies()
            => Ok(await _policyService.GetUserPolicies(GetUserId()));

        [HttpGet("{id}")]
        public async Task<IActionResult> GetPolicyById(Guid id)
            => Ok(await _policyService.GetPolicyByIdAsync(id, GetUserId()));

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> CancelPolicy(Guid id)
        {
            var result = await _policyService.CancelPolicyAsync(id, GetUserId());
            return Ok(new { message = result });
        }

        [HttpPost("{id}/renew")]
        public async Task<IActionResult> RenewPolicy(Guid id)
        {
            try
            {
                var result = await _policyService.RenewPolicyAsync(id, GetUserId());
                return Ok(result);
            }
            catch (KeyNotFoundException ex)       { return NotFound(new { message = ex.Message }); }
            catch (UnauthorizedAccessException ex) { return Forbid(); }
            catch (InvalidOperationException ex)   { return BadRequest(new { message = ex.Message }); }
            catch (ArgumentException ex)           { return BadRequest(new { message = ex.Message }); }
            catch (Exception ex)                   { return StatusCode(500, new { message = "An unexpected error occurred: " + ex.Message }); }
        }

        [HttpGet("{id}/download")]
        public async Task<IActionResult> DownloadPolicy(Guid id)
        {
            var userId = GetUserId();
            // Verify the policy belongs to this user before generating the document
            var policy = await _policyService.GetPolicyByIdAsync(id, userId);

            // Build a plain-text policy summary as a PDF-like text document.
            // In production this would use a PDF library (e.g. iTextSharp / QuestPDF).
            var lines = new List<string>
            {
                "========================================",
                "         SECURELIFE INSURANCE PORTAL   ",
                "           POLICY DOCUMENT             ",
                "========================================",
                "",
                $"Policy ID       : {policy.PolicyId}",
                $"Policy Type     : {policy.PolicyType} Insurance",
                $"Status          : {policy.Status}",
                $"Premium Freq.   : {policy.PremiumFrequency}",
                $"Total Premium   : INR {policy.TotalPremium:N2}",
                $"Paid Amount     : INR {policy.PaidAmount:N2}",
                $"Remaining       : INR {policy.RemainingAmount:N2}",
                $"Created On      : {policy.CreatedAt:dd MMM yyyy}",
                $"Start Date      : {(policy.StartDate.HasValue ? policy.StartDate.Value.ToString("dd MMM yyyy") : "—")}",
                $"End Date        : {(policy.EndDate.HasValue   ? policy.EndDate.Value.ToString("dd MMM yyyy")   : "—")}",
                "",
            };

            if (policy.HealthDetails != null)
            {
                var h = policy.HealthDetails;
                lines.AddRange(new[]
                {
                    "── Health Details ──────────────────────",
                    $"Age             : {h.Age} years",
                    $"Height          : {h.HeightCm} cm",
                    $"Weight          : {h.WeightKg} kg",
                    $"Smoker          : {(h.IsSmoker ? "Yes" : "No")}",
                    $"Chronic Disease : {(h.HasChronicDisease ? "Yes" : "No")}",
                    $"Coverage Amount : INR {h.CoverageAmount:N2}",
                    "",
                });
            }

            if (policy.CarDetails != null)
            {
                var c = policy.CarDetails;
                lines.AddRange(new[]
                {
                    "── Vehicle Details ─────────────────────",
                    $"Model           : {c.CarModel}",
                    $"Color           : {c.Color}",
                    $"Year            : {c.Year}",
                    $"VIN             : {c.VIN}",
                    "",
                });
            }

            if (policy.HomeDetails != null)
            {
                var h = policy.HomeDetails;
                lines.AddRange(new[]
                {
                    "── Property Details ────────────────────",
                    $"Property Value  : INR {h.HouseCost:N2}",
                    $"Floors          : {h.Floors}",
                    $"Address         : {h.Address}",
                    "",
                });
            }

            lines.AddRange(new[]
            {
                "========================================",
                "  This is a system-generated document. ",
                "========================================",
            });

            var content = string.Join(Environment.NewLine, lines);
            var bytes   = System.Text.Encoding.UTF8.GetBytes(content);
            var fileName = $"Policy_{id}_{DateTime.UtcNow:yyyyMMdd}.txt";

            return File(bytes, "text/plain", fileName);
        }
    }
}
