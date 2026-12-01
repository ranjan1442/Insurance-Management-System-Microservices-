using AuthService.Application.DTOs;
using Microsoft.AspNetCore.Mvc;
using AuthService.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using AuthService.Application.IServices;

namespace AuthService.Api.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	public class UserController : ControllerBase
	{
		private readonly IUserService _userService;

		public UserController(IUserService userService)
		{
			_userService = userService;
		}

		// POST /api/user/register
		[HttpPost("register")]
		public async Task<IActionResult> Register([FromBody] RegisterDTO dto)
		{
			try
			{
				var result = await _userService.RegisterAsync(dto);
				if (result == null)
					return BadRequest(ApiResponse<string>.FailResponse("Registration failed. Email or username might already exist."));
				return Ok(ApiResponse<AuthResponseDTO>.SuccessResponse(result, "User registered successfully."));
			}
			catch (InvalidOperationException ex)
			{
				return BadRequest(ApiResponse<string>.FailResponse(ex.Message));
			}
			catch (Exception ex)
			{
				return StatusCode(500, ApiResponse<string>.FailResponse(ex.Message));
			}
		}

		// POST /api/user/login
		[HttpPost("login")]
		public async Task<IActionResult> Login([FromBody] LoginDTO dto)
		{
			var result = await _userService.LoginAsync(dto);
			return Ok(ApiResponse<AuthResponseDTO>.SuccessResponse(result, "User logged in successfully."));
		}

		// POST /api/user/logout
		[HttpPost("logout")]
		[Authorize]
		public async Task<IActionResult> Logout([FromQuery] bool confirm, [FromBody] LogOutDTO dto)
		{
			if (!confirm)
				return Ok(ApiResponse<string>.SuccessResponse("Logout cancelled."));
			await _userService.LogoutAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("Logged out successfully."));
		}

		// POST /api/user/refresh-token
		[HttpPost("refresh-token")]
		public async Task<IActionResult> RefreshToken([FromBody] string refreshToken)
		{
			var result = await _userService.RefreshTokenAsync(refreshToken);
			return Ok(ApiResponse<AuthResponseDTO>.SuccessResponse(result, "Token refreshed successfully."));
		}

		// GET /api/user/profile
		[HttpGet("profile")]
		[Authorize]
		public async Task<IActionResult> GetMyProfile()
		{
			var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
			if (userId == null) return Unauthorized();
			var result = await _userService.ViewProfileAsync(userId);
			return Ok(ApiResponse<ProfileDTO>.SuccessResponse(result, "Profile fetched successfully."));
		}

		// PATCH /api/user/profile
		[HttpPatch("profile")]
		[Authorize]
		public async Task<IActionResult> UpdateProfile([FromBody] UpdateProfileDTO dto)
		{
			var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
			if (userId == null) return Unauthorized();
			await _userService.UpdateProfileAsync(userId, dto);
			var updated = await _userService.ViewProfileAsync(userId);
			return Ok(ApiResponse<ProfileDTO>.SuccessResponse(updated, "Profile updated successfully."));
		}

		// GET /api/user/users
		[HttpGet("users")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetAllUsers()
		{
			var result = await _userService.GetAllUsersAsync();
			return Ok(ApiResponse<IList<AdminUserProfileDTO>>.SuccessResponse(result, "Users fetched successfully."));
		}

		// GET /api/user/users/{id} — internal, called by AdminService only
		[HttpGet("users/{id}")]
		[Authorize(Roles = "Admin")]
		[ApiExplorerSettings(IgnoreApi = true)]
		public async Task<IActionResult> GetUserById(Guid id)
		{
			var result = await _userService.GetUserByIdAsync(id);
			return Ok(ApiResponse<AdminUserProfileDTO>.SuccessResponse(result, "User fetched successfully."));
		}

		// PATCH /api/user/users/{id}/deactivate — internal, called by AdminService only
		[HttpPatch("users/{id}/deactivate")]
		[Authorize(Roles = "Admin")]
		[ApiExplorerSettings(IgnoreApi = true)]
		public async Task<IActionResult> DeactivateUser(Guid id)
		{
			await _userService.SetUserActiveStatusAsync(id, false);
			return Ok(ApiResponse<string>.SuccessResponse("User deactivated successfully."));
		}

		// PATCH /api/user/users/{id}/activate — internal, called by AdminService only
		[HttpPatch("users/{id}/activate")]
		[Authorize(Roles = "Admin")]
		[ApiExplorerSettings(IgnoreApi = true)]
		public async Task<IActionResult> ActivateUser(Guid id)
		{
			await _userService.SetUserActiveStatusAsync(id, true);
			return Ok(ApiResponse<string>.SuccessResponse("User activated successfully."));
		}

		// POST /api/user/change-password
		[HttpPost("change-password")]
		[Authorize]
		public async Task<IActionResult> ChangePassword([FromBody] ChangePasswordDTO dto)
		{
			var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
			if (userId == null) return Unauthorized();
			await _userService.ChangePasswordAsync(userId, dto.oldpassword, dto.newpassword);
			return Ok(ApiResponse<string>.SuccessResponse("Password changed successfully."));
		}

		// POST /api/user/delete
		[HttpPost("delete")]
		[Authorize]
		public async Task<IActionResult> DeleteUser([FromBody] DeleteDTO dto)
		{
			string email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
			string result = await _userService.DeleteUserAsync(email, dto);
			return Ok(result);
		}

		// POST /api/user/send-email-confirmation  — works without auth for resend after registration
		[HttpPost("send-email-confirmation")]
		public async Task<IActionResult> SendEmailConfirmation([FromBody] SendOtpDTO? dto)
		{
			// If called with a body (unauthenticated resend), use the email from body
			// If called authenticated, use the email from JWT
			string? email = dto?.Email;
			if (string.IsNullOrWhiteSpace(email))
				email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;

			if (string.IsNullOrWhiteSpace(email))
				return BadRequest(ApiResponse<string>.FailResponse("Email is required."));

			await _userService.SendEmailConfirmationAsync(email);
			return Ok(ApiResponse<string>.SuccessResponse("OTP sent to your email."));
		}

		// POST /api/user/verify-email
		[HttpPost("verify-email")]
		public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDTO dto)
		{
			await _userService.VerifyEmailAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("Email confirmed successfully."));
		}

		// POST /api/user/forgot-password
		[HttpPost("forgot-password")]
		public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO dto)
		{
			await _userService.ForgotPasswordAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("OTP sent to your email."));
		}

		// POST /api/user/reset-password
		[HttpPost("reset-password")]
		public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO dto)
		{
			await _userService.ResetPasswordAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("Password reset successfully."));
		}
	}
}
