using System;
using System.Collections.Generic;
using System.Text;
using AuthService.Domain.Entities;
using AuthService.Domain.IRepositories;
using AuthService.Infrastructure.Identity;
using AuthService.Infrastructure.Persistance;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Infrastructure.Repositories
{
	public class UserRepository : IUserRepository
	{
		private readonly UserManager<ApplicationUser> _userManager;
		private readonly UserDbContext _dbContext;

		public UserRepository(UserManager<ApplicationUser> userManager, UserDbContext dbContext)
		{
			_userManager = userManager;
			_dbContext = dbContext;

		}


		//--------------------------------------------MAPPING-----------------------------------------
		private User MapToDomain(ApplicationUser appUser)
		{
			if (appUser == null) return null!;
			return new User
			{
				Id = appUser.Id,
				UserName = appUser.UserName,
				Email = appUser.Email,
				FullName = appUser.FullName,
				PhoneNumber = appUser.PhoneNumber,
				ProfilePhotoUrl = appUser.ProfilePhotoUrl,
				IsActive = appUser.IsActive,
				CreatedAt = appUser.CreatedAt,
				IsEmailConfirmed = appUser.EmailConfirmed
			};
		}
		private ApplicationUser MapToApplicationUser(User user)
		{
			return new ApplicationUser
			{
				Id = user.Id,
				UserName = user.UserName,
				Email = user.Email,
				FullName = user.FullName,
				PhoneNumber = user.PhoneNumber,
				ProfilePhotoUrl = user.ProfilePhotoUrl,
				IsActive = user.IsActive,
				CreatedAt = user.CreatedAt,
				EmailConfirmed = user.IsEmailConfirmed
			};
		}

		//SAVE CHANGES
		public async Task SaveAsync()
		{
			await _dbContext.SaveChangesAsync();
		}



		// FIND BY EMAIL ID
		public async Task<User?> FindByEmailAsync(string email)
		{
			var appUser = await _userManager.FindByEmailAsync(email);
			if (appUser == null)
				return null;
			return MapToDomain(appUser);
		}


		// FIND BY ID
		public async Task<User?> FindByIdAsync(string id)
		{
			var appUser = await _userManager.FindByIdAsync(id);
			if (appUser == null)
				return null;
			return MapToDomain(appUser);
		}


		// CREATE USER
		public async Task<bool> CreateUserAsync(User user, string password)
		{
			var appUser = MapToApplicationUser(user);
			var result = await _userManager.CreateAsync(appUser, password);
			if (!result.Succeeded)
			{
				var errors = string.Join(" ", result.Errors.Select(e => e.Description));
				throw new InvalidOperationException(errors);
			}
			return true;
		}


		// UPDATE USER
		public async Task<bool> UpdateUserAsync(User user)
		{
			var appUser = await _userManager.FindByIdAsync(user.Id.ToString());
			if (appUser == null)
				return false;

			// Update properties on the tracked entity
			appUser.UserName = user.UserName;
			appUser.Email = user.Email;
			appUser.FullName = user.FullName;
			appUser.PhoneNumber = user.PhoneNumber;
			appUser.ProfilePhotoUrl = user.ProfilePhotoUrl;
			appUser.IsActive = user.IsActive;
			appUser.EmailConfirmed = user.IsEmailConfirmed;

			var result = await _userManager.UpdateAsync(appUser);
			return result.Succeeded;
		}



		// GET USER ROLES
		public async Task<IList<string>> GetUserRolesAsync(User user)
		{
			var appUser = await _userManager.FindByIdAsync(user.Id.ToString());
			if (appUser == null)
				return new List<string>();


			return await _userManager.GetRolesAsync(appUser);
		}


		// ADD USER TO ROLE — uses normalized name lookup for reliability
		public async Task<bool> AddUserToRoleAsync(User user, string role)
		{
			var appUser = await _userManager.FindByIdAsync(user.Id.ToString());
			if (appUser == null)
				return false;

			// Find role by normalized name to handle any case variation
			var normalizedRole = role.ToUpperInvariant();
			var roleEntity = await _dbContext.Roles
				.FirstOrDefaultAsync(r => r.NormalizedName == normalizedRole);

			if (roleEntity == null)
				throw new InvalidOperationException($"Role '{role}' does not exist.");

			// Use the exact role name from DB to ensure Identity finds it
			var result = await _userManager.AddToRoleAsync(appUser, roleEntity.Name!);
			return result.Succeeded;
		}



		// CHECK PASSWORD
		public async Task<bool> CheckPasswordAsync(User user, string password)
		{
			var appUser = await _userManager.FindByIdAsync(user.Id.ToString());
			if (appUser == null)
				return false;
			return await _userManager.CheckPasswordAsync(appUser, password);
		}



		// CHANGE PASSWORD
		public async Task<bool> ChangePasswordAsync(string userid, string currentPassword, string newPassword)
		{
			var appUser = await _userManager.FindByIdAsync(userid);
			if (appUser == null)
				return false;

			var result = await _userManager.ChangePasswordAsync(appUser, currentPassword, newPassword);
			if (!result.Succeeded)
			{
				var errors = string.Join(", ", result.Errors.Select(e => e.Description));
				throw new InvalidOperationException($"Password change failed: {errors}");
			}
			return true;
		}


		// SAVE REFRESH TOKEN
		public async Task<bool> SaveRefreshTokenAsync(RefreshToken token)
		{
			await _dbContext.RefreshTokens.AddAsync(token);
			await _dbContext.SaveChangesAsync();
			return true;
		}


		// GET REFRESH TOKEN
		public async Task<RefreshToken?> GetRefreshTokenAsync(string token)
		{
			return await _dbContext.RefreshTokens
				.FirstOrDefaultAsync(x => x.Token == token && x.RevokedAt == null);
		}


		// GET REFRESH TOKEN BY USERID
		public async Task<RefreshToken?> GetRefreshTokenByUserIdAsync(string userId)
		{
			return await _dbContext.RefreshTokens
				.FirstOrDefaultAsync(x => x.UserId.ToString() == userId && x.RevokedAt == null);
		}


		// GET ALL USERS
		public async Task<IList<User>> GetAllUsersAsync()
		{
			var appUsers = await _userManager.Users.ToListAsync();
			return appUsers.Select(MapToDomain).ToList();
		}

		// GET ALL CUSTOMERS — single JOIN query, no N+1
		public async Task<IList<User>> GetAllCustomersAsync()
		{
			var customerUsers = await (
				from user in _userManager.Users
				join userRole in _dbContext.UserRoles on user.Id equals userRole.UserId
				join role in _dbContext.Roles on userRole.RoleId equals role.Id
				where role.NormalizedName == "CUSTOMER"
				select user
			).ToListAsync();

			return customerUsers.Select(MapToDomain).ToList();
		}


		// REVOKE REFRESH TOKEN
		public async Task<bool> RevokeRefreshTokenAsync(RefreshToken refreshToken)
		{
			refreshToken.RevokedAt = DateTime.UtcNow;
			await _dbContext.SaveChangesAsync();
			return true;
		}

		// DELETE USER (soft delete)
		public async Task<bool> DeleteUserAsync(User user, string password)
		{
			var appUser = await _userManager.FindByIdAsync(user.Id.ToString());
			if (appUser == null) return false;
			appUser.IsActive = false;
			var result = await _userManager.UpdateAsync(appUser);
			return result.Succeeded;
		}

		// SAVE EMAIL OTP
		public async Task<bool> SaveEmailOtpAsync(EmailConfirmationOtp otp)
		{
			await _dbContext.EmailConfirmationOtps.AddAsync(otp);
			await _dbContext.SaveChangesAsync();
			return true;
		}

		// GET LATEST EMAIL OTP
		public async Task<EmailConfirmationOtp?> GetLatestEmailOtpAsync(Guid userId)
		{
			return await _dbContext.EmailConfirmationOtps
				.Where(x => x.UserId == userId && !x.IsUsed)
				.OrderByDescending(x => x.ExpiresAt)
				.FirstOrDefaultAsync();
		}

		// MARK EMAIL CONFIRMED
		public async Task<bool> MarkEmailConfirmedAsync(Guid userId)
		{
			var appUser = await _userManager.FindByIdAsync(userId.ToString());
			if (appUser == null) return false;
			appUser.EmailConfirmed = true;
			var result = await _userManager.UpdateAsync(appUser);
			return result.Succeeded;
		}

		// SAVE PASSWORD RESET OTP
		public async Task<bool> SavePasswordResetOtpAsync(PasswordResetOtp otp)
		{
			await _dbContext.PasswordResetOtps.AddAsync(otp);
			await _dbContext.SaveChangesAsync();
			return true;
		}

		// GET LATEST PASSWORD RESET OTP
		public async Task<PasswordResetOtp?> GetLatestPasswordResetOtpAsync(Guid userId)
		{
			return await _dbContext.PasswordResetOtps
				.Where(x => x.UserId == userId && !x.IsUsed)
				.OrderByDescending(x => x.ExpiresAt)
				.FirstOrDefaultAsync();
		}

		// RESET PASSWORD
		public async Task<bool> ResetPasswordAsync(User user, string newPassword)
		{
			var appUser = await _userManager.FindByIdAsync(user.Id.ToString());
			if (appUser == null) return false;
			await _userManager.RemovePasswordAsync(appUser);
			var result = await _userManager.AddPasswordAsync(appUser, newPassword);
			return result.Succeeded;
		}

	}
}
