using AdminService.Application.DTOs;
using AdminService.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Api.Controllers
{
	[Route("api/admin/policies")]
	[ApiController]
	[Authorize(Roles = "Admin")]
	public class AdminPolicyController : ControllerBase
	{
		private readonly IAdminPolicyService _adminPolicyService;

		public AdminPolicyController(IAdminPolicyService adminPolicyService)
		{
			_adminPolicyService = adminPolicyService;
		}

		// GET /api/admin/policies
		[HttpGet]
		public async Task<IActionResult> GetAllPolicies([FromQuery] AdminPolicyFilterDTO filter)
		{
			var result = await _adminPolicyService.GetAllPoliciesAsync(filter);
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/policies/{id}
		[HttpGet("{id}")]
		public async Task<IActionResult> GetPolicyById(Guid id)
		{
			var result = await _adminPolicyService.GetPolicyByIdAsync(id);
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/policies/stats
		[HttpGet("stats")]
		public async Task<IActionResult> GetStats()
		{
			var result = await _adminPolicyService.GetPolicyStatsAsync();
			return Ok(new { success = true, data = result });
		}

		// POST /api/admin/policies/{id}/cancel
		[HttpPost("{id}/cancel")]
		public async Task<IActionResult> CancelPolicy(Guid id)
		{
			var result = await _adminPolicyService.CancelPolicyAsync(id);
			return Ok(new { success = true, message = result.Message });
		}

		// PATCH /api/admin/policies/{id}/status
		[HttpPatch("{id}/status")]
		public async Task<IActionResult> UpdatePolicyStatus(Guid id, [FromBody] PolicyStatusUpdateDTO dto)
		{
			var result = await _adminPolicyService.UpdatePolicyStatusAsync(id, dto.Status);
			return Ok(new { success = true, data = result, message = result.Message });
		}
	}
}
