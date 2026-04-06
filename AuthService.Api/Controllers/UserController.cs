using System.Net;
using AuthService.Application.DTOs;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using AuthService.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using AuthService.Application.IServices;

namespace AuthService.Api.Controllers
{
	[Route("api/[controller]")]
	[ApiController]
	//[Authorize]
	public class UserController : ControllerBase
	{
		private readonly IUserService _userService;
		public UserController(IUserService userService)
		{
			_userService = userService;
		}



		[HttpPost("register")]

		//[ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.OK)]
		//[ProducesResponseType(typeof(ApiResponse<string>), (int)HttpStatusCode.BadRequest)]
		public async Task<IActionResult> Register([FromBody] RegisterDTO dto)
		{
			try
			{
				var result = await _userService.RegisterAsync(dto);
				if (result==null)
					return BadRequest(ApiResponse<string>.FailResponse("Registration failed. Email or username might already exist."));
				return Ok(ApiResponse<AuthResponseDTO>.SuccessResponse(result, "User registered successfully."));
			}
			catch (Exception ex)
			{
				return StatusCode(500, ApiResponse<string>.FailResponse("Error during registration.", new List<string> { ex.Message }));
			}
		}

		[HttpPost("refresh-token")]
		public async Task<IActionResult> RefreshToken([FromBody] string refreshToken)
		{
			var result = await _userService.RefreshTokenAsync(refreshToken);
			return Ok(ApiResponse<AuthResponseDTO>.SuccessResponse(result, "Token refreshed successfully."));
		}

		[HttpPost("Login")]
		public async Task<IActionResult> Login([FromBody] LoginDTO dto)
		{
			var result = await _userService.LoginAsync(dto);
			return Ok(ApiResponse<AuthResponseDTO>.SuccessResponse(result, "User Logged in successfully."));
		}

		[HttpPost("logout")]
		[Authorize]
		public async Task<IActionResult> Logout([FromQuery] bool confirm, [FromBody] LogOutDTO dto)
		{
			if (!confirm)
				return Ok(ApiResponse<string>.SuccessResponse("Logout cancelled."));

			await _userService.LogoutAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("Logged out successfully."));
		}


		[HttpGet("ViewProfile")]
		[Authorize]
		public async Task<IActionResult> GetMyProfile()
		{
			var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
			if (userId == null) return Unauthorized();
			var result = await _userService.ViewProfileAsync(userId);
			return Ok(ApiResponse<ProfileDTO>.SuccessResponse(result, "Profile fetched successfully."));
		}

		[HttpGet("GetAllUsers")]
		[Authorize(Roles = "Admin")]
		public async Task<IActionResult> GetAllUsers()
		{
			var result = await _userService.GetAllUsersAsync();
			return Ok(ApiResponse<IList<ProfileDTO>>.SuccessResponse(result, "Users fetched successfully."));
		}

		[HttpPost("ChangePassword")]
		[Authorize]
		public async Task<IActionResult> ChangePasswordAsync([FromBody] ChangePasswordDTO dto)		{
			var userId = User.FindFirst(System.Security.Claims.ClaimTypes.NameIdentifier)?.Value;
			if (userId == null) return Unauthorized();
			await _userService.ChangePasswordAsync(userId, dto.oldpassword, dto.newpassword);
			return Ok(ApiResponse<string>.SuccessResponse("Password changed successfully."));
		}



		[HttpPost("DeleteUser")]
		[Authorize]
		public async Task<IActionResult> DeleteUserAsync([FromBody] DeleteDTO dto)
		{
			string email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
			string result = await _userService.DeleteUserAsync(email, dto);
			return Ok(result);
		}

		[HttpPost("send-email-confirmation")]
		[Authorize]
		public async Task<IActionResult> SendEmailConfirmation()
		{
			var email = User.FindFirst(System.Security.Claims.ClaimTypes.Email)?.Value;
			if (email == null) return Unauthorized();
			await _userService.SendEmailConfirmationAsync(email);
			return Ok(ApiResponse<string>.SuccessResponse("OTP sent to your email."));
		}

		[HttpPost("verify-email")]
		public async Task<IActionResult> VerifyEmail([FromBody] VerifyEmailDTO dto)
		{
			await _userService.VerifyEmailAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("Email confirmed successfully."));
		}

		[HttpPost("forgot-password")]
		public async Task<IActionResult> ForgotPassword([FromBody] ForgotPasswordDTO dto)
		{
			await _userService.ForgotPasswordAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("OTP sent to your email."));
		}

		[HttpPost("reset-password")]
		public async Task<IActionResult> ResetPassword([FromBody] ResetPasswordDTO dto)
		{
			await _userService.ResetPasswordAsync(dto);
			return Ok(ApiResponse<string>.SuccessResponse("Password reset successfully."));
		}
	}
}
