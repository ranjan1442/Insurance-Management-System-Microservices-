using System;
using System.Collections.Generic;
using System.Text;
using AuthService.Domain.Entities;

namespace AuthService.Domain.IRepositories
{
	public interface IUserRepository
	{
		Task<User?> FindByEmailAsync(string email);
		Task<User?> FindByIdAsync(string id);
		Task<bool> CreateUserAsync(User user, string password);
		Task<bool> CheckPasswordAsync(User user, string password);
		Task<bool> UpdateUserAsync(User user);
		Task<IList<string>> GetUserRolesAsync(User user);
		Task<bool> AddUserToRoleAsync(User user, string role);
		Task<bool> ChangePasswordAsync(string userid, string currentPassword, string newPassword);
		Task<bool> SaveRefreshTokenAsync(RefreshToken token);
		Task<RefreshToken?> GetRefreshTokenAsync(string token);
		Task<RefreshToken?> GetRefreshTokenByUserIdAsync(string userId);
		Task<bool> RevokeRefreshTokenAsync(RefreshToken refreshToken);
		Task<IList<User>> GetAllUsersAsync();
		Task<IList<User>> GetAllCustomersAsync();
		Task<bool> DeleteUserAsync(User user, string password);
		Task<bool> SaveEmailOtpAsync(EmailConfirmationOtp otp);
		Task<EmailConfirmationOtp?> GetLatestEmailOtpAsync(Guid userId);
		Task<bool> MarkEmailConfirmedAsync(Guid userId);
		Task<bool> SavePasswordResetOtpAsync(PasswordResetOtp otp);
		Task<PasswordResetOtp?> GetLatestPasswordResetOtpAsync(Guid userId);
		Task<bool> ResetPasswordAsync(User user, string newPassword);
	}
}
