using System;
using System.Collections.Generic;
using System.Text;
using AuthService.Application.DTOs;
using AuthService.Domain.Entities;


namespace AuthService.Application.IServices
{
	public interface IUserService
	{
		Task<AuthResponseDTO> RegisterAsync(RegisterDTO dto);
		Task<AuthResponseDTO> LoginAsync(LoginDTO dto);
		Task<AuthResponseDTO> RefreshTokenAsync(string refreshToken);
		Task LogoutAsync(LogOutDTO dto);
		Task<ProfileDTO> ViewProfileAsync(string id);
		Task UpdateProfileAsync(string userId, UpdateProfileDTO dto);
		Task<IList<AdminUserProfileDTO>> GetAllUsersAsync();
		Task<AdminUserProfileDTO> GetUserByIdAsync(Guid userId);
		Task SetUserActiveStatusAsync(Guid userId, bool isActive);

		Task<bool> ChangePasswordAsync(string userId, string currentPassword, string newPassword);
		Task<string> DeleteUserAsync(string email, DeleteDTO dto);
		Task SendEmailConfirmationAsync(string email);
		Task<bool> VerifyEmailAsync(VerifyEmailDTO dto);
		Task ForgotPasswordAsync(ForgotPasswordDTO dto);
		Task<bool> ResetPasswordAsync(ResetPasswordDTO dto);
	}
}