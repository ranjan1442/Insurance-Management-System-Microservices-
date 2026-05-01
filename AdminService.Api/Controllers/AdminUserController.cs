using AdminService.Application.IServices;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace AdminService.Api.Controllers
{
	[Route("api/admin/users")]
	[ApiController]
	[Authorize(Roles = "Admin")]
	public class AdminUserController : ControllerBase
	{
		private readonly IAdminUserService _adminUserService;

		public AdminUserController(IAdminUserService adminUserService)
		{
			_adminUserService = adminUserService;
		}

		// GET /api/admin/users
		[HttpGet]
		public async Task<IActionResult> GetAllUsers()
		{
			var result = await _adminUserService.GetAllUsersAsync();
			return Ok(new { success = true, data = result });
		}

		// GET /api/admin/users/{id}
		[HttpGet("{id}")]
		public async Task<IActionResult> GetUserById(Guid id)
		{
			var result = await _adminUserService.GetUserByIdAsync(id);
			return Ok(new { success = true, data = result });
		}

		// PATCH /api/admin/users/{id}/deactivate
		[HttpPatch("{id}/deactivate")]
		public async Task<IActionResult> DeactivateUser(Guid id)
		{
			await _adminUserService.DeactivateUserAsync(id);
			return Ok(new { success = true, message = "User deactivated successfully." });
		}

		// PATCH /api/admin/users/{id}/activate
		[HttpPatch("{id}/activate")]
		public async Task<IActionResult> ActivateUser(Guid id)
		{
			await _adminUserService.ActivateUserAsync(id);
			return Ok(new { success = true, message = "User activated successfully." });
		}
	}
}
