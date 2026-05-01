using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyService.Application.DTOs;
using PolicyService.Application.Interfaces;

namespace PolicyService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize(Roles = "Admin")]
    public class AdminController : ControllerBase
    {
        private readonly IPolicyService _policyService;

        public AdminController(IPolicyService policyService)
        {
            _policyService = policyService;
        }

        // GET /api/admin/policies?status=Active&policyType=Car&page=1&pageSize=10
        [HttpGet("policies")]
        public async Task<IActionResult> GetAllPolicies([FromQuery] AdminPolicyFilterDTO filter)
            => Ok(await _policyService.GetAllPoliciesAsync(filter));

        // GET /api/admin/policies/{id}
        [HttpGet("policies/{id}")]
        public async Task<IActionResult> GetPolicyById(Guid id)
            => Ok(await _policyService.AdminGetPolicyByIdAsync(id));

        // GET /api/admin/stats
        [HttpGet("stats")]
        public async Task<IActionResult> GetStats()
            => Ok(await _policyService.GetPolicyStatsAsync());

        // POST /api/admin/policies/{id}/cancel
        [HttpPost("policies/{id}/cancel")]
        public async Task<IActionResult> ForceCancelPolicy(Guid id)
        {
            var result = await _policyService.CancelPolicyAsync(id, Guid.Empty);
            return Ok(new { message = result });
        }

        // PATCH /api/admin/policies/{id}/status
        [HttpPatch("policies/{id}/status")]
        public async Task<IActionResult> UpdatePolicyStatus(Guid id, [FromBody] UpdatePolicyStatusDTO dto)
        {
            var result = await _policyService.UpdatePolicyStatusAsync(id, dto.Status);
            return Ok(new { success = true, message = result });
        }
    }

    public class UpdatePolicyStatusDTO
    {
        public string Status { get; set; }
    }
}
