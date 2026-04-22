using AdminService.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Api.Controllers
{
	[Route("api/admin/reports")]
	[ApiController]
	[Authorize(Roles = "Admin")]
	public class AdminReportController : ControllerBase
	{
		private readonly IAdminReportService _reportService;

		public AdminReportController(IAdminReportService reportService)
		{
			_reportService = reportService;
		}

		// GET /api/admin/reports/dashboard
		[HttpGet("dashboard")]
		public async Task<IActionResult> GetDashboard()
		{
			var result = await _reportService.GetDashboardAsync();
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/reports/claims
		[HttpGet("claims")]
		public async Task<IActionResult> GetClaimStats()
		{
			var result = await _reportService.GetClaimStatsAsync();
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/reports/policies
		[HttpGet("policies")]
		public async Task<IActionResult> GetPolicyStats()
		{
			var result = await _reportService.GetPolicyStatsAsync();
			return Ok(new { success = true, data = result });
		}
	}
}
