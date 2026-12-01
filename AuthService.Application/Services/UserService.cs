using System;
using System.Collections.Generic;
using System.Data;
using System.IdentityModel.Tokens.Jwt;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using AuthService.Application.DTOs;
using AuthService.Application.IServices;
using AuthService.Domain.Entities;
using AuthService.Domain.IRepositories;
using Microsoft.Extensions.Configuration;
using Microsoft.IdentityModel.Tokens;

namespace AuthService.Application.Services
{
	public class UserService : IUserService
	{
		private readonly IUserRepository _userRepository;
		private readonly IConfiguration _configuration;
		private readonly IEmailService _emailService;

		public UserService(IUserRepository userRepository, IConfiguration configuration, IEmailService emailService)
		{
			_userRepository  = userRepository;
			_configuration   = configuration;
			_emailService    = emailService;
		}


		// REGISTER — called only after OTP is verified
		public async Task<AuthResponseDTO> RegisterAsync(RegisterDTO dto)
		{
			if (await _userRepository.FindByEmailAsync(dto.Email) != null)
				throw new InvalidOperationException("Email is already registered");

			var user = new User
			{
				Id = Guid.NewGuid(),
				UserName = dto.UserName,
				Email = dto.Email,
				PhoneNumber = dto.PhoneNumber,
				FullName = dto.FullName,
				CreatedAt = DateTime.UtcNow,
				IsActive = true,
				IsEmailConfirmed = false   // must verify via OTP before login
			};

			var created = await _userRepository.CreateUserAsync(user, dto.Password);
			if (!created)
				throw new InvalidOperationException("User registration failed");

			await _userRepository.AddUserToRoleAsync(user, dto.Role.ToUpperInvariant());

			// Send OTP for email verification
			var otp = new Random().Next(100000, 999999).ToString();
			await _userRepository.SaveEmailOtpAsync(new Domain.Entities.EmailConfirmationOtp
			{
				Id = Guid.NewGuid(),
				UserId = user.Id,
				Otp = otp,
				ExpiresAt = DateTime.UtcNow.AddMinutes(10),
				IsUsed = false
			});
			await _emailService.SendOtpEmailAsync(dto.Email, otp);

			return await GenerateTokenAsync(user);
		}


		// LOGIN
		public async Task<AuthResponseDTO> LoginAsync(LoginDTO dto)
		{
			var user = await _userRepository.FindByEmailAsync(dto.emailId)
				?? throw new KeyNotFoundException("No account found with this email");

			if (!await _userRepository.CheckPasswordAsync(user, dto.password))
				throw new UnauthorizedAccessException("Invalid password");

			if (!user.IsActive)
				throw new UnauthorizedAccessException("This account has been deactivated");

			//if (!user.IsEmailConfirmed)
			//	throw new UnauthorizedAccessException("EMAIL_NOT_VERIFIED");

			return await GenerateTokenAsync(user);
		}



		//GENERATE TOKEN
		public async Task<AuthResponseDTO> GenerateTokenAsync(User user)
		{
			var claims = new List<Claim>
			{
			   new (ClaimTypes.NameIdentifier, user.Id.ToString()),
			   new (ClaimTypes.Email, user.Email),
			   new (ClaimTypes.Name, $"{user.FullName}"),
			   new (JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString())
			};

			var roles = await _userRepository.GetUserRolesAsync(user);
			claims.AddRange(roles.Select(r => new Claim(ClaimTypes.Role, r)));

			var key = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_configuration["Jwt:Key"]!));
			var creds = new SigningCredentials(key, SecurityAlgorithms.HmacSha256);
			var expiry = DateTime.UtcNow.AddMinutes(2);

			var token = new JwtSecurityToken(
				issuer: _configuration["Jwt:Issuer"],
				audience: _configuration["Jwt:Audience"],
				claims: claims,
				expires: expiry,
				signingCredentials: creds
			);


			// Revoke existing active refresh token for this user, then insert new one
			var existingToken = await _userRepository.GetRefreshTokenByUserIdAsync(user.Id.ToString());
			if (existingToken != null)
				await _userRepository.RevokeRefreshTokenAsync(existingToken);

			var newRefreshToken = new RefreshToken
			{
				Id = Guid.NewGuid(),
				UserId = user.Id,
				Token = Convert.ToBase64String(RandomNumberGenerator.GetBytes(64)),
				CreatedAt = DateTime.UtcNow,
				CreatedByIp = "system",
				ExpiresAt = DateTime.UtcNow.AddDays(2)
			};
			await _userRepository.SaveRefreshTokenAsync(newRefreshToken);
			//await _unitOfWork.SaveChangesAsync();
			return new AuthResponseDTO
			{
				AccessToken = new JwtSecurityTokenHandler().WriteToken(token),
				RefreshToken = newRefreshToken.Token,
				Expiry = expiry,
				Email = user.Email,
				Role = roles.FirstOrDefault() ?? "Customer"
			};
		}





		//REFRESH TOKEN
		public async Task<AuthResponseDTO> RefreshTokenAsync(string refreshToken)
		{
			var existing = await _userRepository.GetRefreshTokenAsync(refreshToken)
				?? throw new KeyNotFoundException("Invalid refresh token");

			if (!existing.IsActive)
				throw new UnauthorizedAccessException("Refresh token has expired or been revoked");

			var user = await _userRepository.FindByIdAsync(existing.UserId.ToString())
				?? throw new KeyNotFoundException("User not found");

			await _userRepository.RevokeRefreshTokenAsync(existing);
			return await GenerateTokenAsync(user);
		}


		// LOG OUT
		public async Task LogoutAsync(LogOutDTO dto)
		{
			var refreshToken = await _userRepository.GetRefreshTokenAsync(dto.RefreshToken);

			// Token not found or already revoked — treat as already logged out, no error
			if (refreshToken == null || !refreshToken.IsActive)
				return;

			await _userRepository.RevokeRefreshTokenAsync(refreshToken);
		}



		// VIEW PROFILE
		public async Task<ProfileDTO> ViewProfileAsync(string id)
		{
			var result = await _userRepository.FindByIdAsync(id);
			return new ProfileDTO
			{
				Name = result.FullName,
				Email = result.Email,
				PhoneNo = result.PhoneNumber
			};
		}

		// UPDATE PROFILE
		public async Task UpdateProfileAsync(string userId, UpdateProfileDTO dto)
		{
			var user = await _userRepository.FindByIdAsync(userId)
				?? throw new KeyNotFoundException("User not found");

			if (!string.IsNullOrWhiteSpace(dto.FullName))
				user.FullName = dto.FullName.Trim();

			if (!string.IsNullOrWhiteSpace(dto.PhoneNumber))
				user.PhoneNumber = dto.PhoneNumber.Trim();

			await _userRepository.UpdateUserAsync(user);
		}


		// GET ALL USERS (customers only) — single JOIN query, no N+1
		public async Task<IList<AdminUserProfileDTO>> GetAllUsersAsync()
		{
			var customers = await _userRepository.GetAllCustomersAsync();
			return customers.Select(u => new AdminUserProfileDTO
			{
				UserId    = u.Id,
				Name      = u.FullName,
				Email     = u.Email,
				PhoneNo   = u.PhoneNumber,
				IsActive  = u.IsActive,
				CreatedAt = u.CreatedAt
			}).ToList();
		}		// GET USER BY ID
		public async Task<AdminUserProfileDTO> GetUserByIdAsync(Guid userId)
		{
			var user = await _userRepository.FindByIdAsync(userId.ToString())
				?? throw new KeyNotFoundException("User not found");

			return new AdminUserProfileDTO
			{
				UserId = user.Id,
				Name = user.FullName,
				Email = user.Email,
				PhoneNo = user.PhoneNumber,
				IsActive = user.IsActive,
				CreatedAt = user.CreatedAt
			};
		}

		// ACTIVATE / DEACTIVATE USER
		public async Task SetUserActiveStatusAsync(Guid userId, bool isActive)
		{
			var user = await _userRepository.FindByIdAsync(userId.ToString())
				?? throw new KeyNotFoundException("User not found");

			user.IsActive = isActive;
			await _userRepository.UpdateUserAsync(user);
		}



		// CHANGE PASSWORD
		public async Task<bool> ChangePasswordAsync(string userId, string currentPassword, string newPassword)
		{
			var user = await _userRepository.FindByIdAsync(userId)
				?? throw new KeyNotFoundException("User not found");

			// Verify current password before allowing change
			if (!await _userRepository.CheckPasswordAsync(user, currentPassword))
				throw new UnauthorizedAccessException("Current password is incorrect.");

			var result = await _userRepository.ChangePasswordAsync(userId, currentPassword, newPassword);
			if (!result)
				throw new InvalidOperationException("Password change failed. Ensure the new password meets the requirements.");

			// Revoke refresh token so user must log in again with new password
			var refreshToken = await _userRepository.GetRefreshTokenByUserIdAsync(userId);
			if (refreshToken != null)
				await _userRepository.RevokeRefreshTokenAsync(refreshToken);

			return true;
		}


		//DELETE USER
		public async Task<string> DeleteUserAsync(string email, DeleteDTO dto)
		{
			User user = await _userRepository.FindByEmailAsync(email);
			if (user == null) return "User not found";
			if (!user.IsActive) return "User is already InActive";
			if (!await _userRepository.CheckPasswordAsync(user, dto.Password)) return "password is incorrect";
			if (await _userRepository.DeleteUserAsync(user, dto.Password)) return "User successfully deleted";
			return "User is not deleted";
		}

		// SEND EMAIL CONFIRMATION OTP — works for both initial send and resend
		public async Task SendEmailConfirmationAsync(string email)
		{
			var user = await _userRepository.FindByEmailAsync(email)
				?? throw new KeyNotFoundException("User not found");

			// Always send a fresh OTP regardless of current confirmation status
			var otp = new Random().Next(100000, 999999).ToString();
			await _userRepository.SaveEmailOtpAsync(new Domain.Entities.EmailConfirmationOtp
			{
				Id = Guid.NewGuid(),
				UserId = user.Id,
				Otp = otp,
				ExpiresAt = DateTime.UtcNow.AddMinutes(5),
				IsUsed = false
			});

			await _emailService.SendOtpEmailAsync(email, otp);
		}

		// VERIFY EMAIL OTP
		public async Task<bool> VerifyEmailAsync(VerifyEmailDTO dto)
		{
			var user = await _userRepository.FindByEmailAsync(dto.Email)
				?? throw new KeyNotFoundException("User not found");

			var otpRecord = await _userRepository.GetLatestEmailOtpAsync(user.Id)
				?? throw new KeyNotFoundException("No OTP found. Please request a new one");

			if (!otpRecord.IsValid)
				throw new InvalidOperationException("OTP has expired or already been used");

			if (otpRecord.Otp != dto.Otp)
				throw new ArgumentException("Invalid OTP");

			otpRecord.IsUsed = true;
			await _userRepository.MarkEmailConfirmedAsync(user.Id);
			return true;
		}

		// FORGOT PASSWORD
		public async Task ForgotPasswordAsync(ForgotPasswordDTO dto)
		{
			var user = await _userRepository.FindByEmailAsync(dto.Email)
				?? throw new KeyNotFoundException("No account found with this email");

			var otp = new Random().Next(100000, 999999).ToString();
			await _userRepository.SavePasswordResetOtpAsync(new Domain.Entities.PasswordResetOtp
			{
				Id = Guid.NewGuid(),
				UserId = user.Id,
				Otp = otp,
				ExpiresAt = DateTime.UtcNow.AddMinutes(10),
				IsUsed = false
			});

			await _emailService.SendOtpEmailAsync(dto.Email, otp);
		}

		// RESET PASSWORD
		public async Task<bool> ResetPasswordAsync(ResetPasswordDTO dto)
		{
			var user = await _userRepository.FindByEmailAsync(dto.Email)
				?? throw new KeyNotFoundException("User not found");

			var otpRecord = await _userRepository.GetLatestPasswordResetOtpAsync(user.Id)
				?? throw new KeyNotFoundException("No OTP found. Please request a new one");

			if (!otpRecord.IsValid)
				throw new InvalidOperationException("OTP has expired or already been used");

			if (otpRecord.Otp != dto.Otp)
				throw new ArgumentException("Invalid OTP");

			otpRecord.IsUsed = true;
			return await _userRepository.ResetPasswordAsync(user, dto.NewPassword);
		}
	}
}
