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
	}
}
