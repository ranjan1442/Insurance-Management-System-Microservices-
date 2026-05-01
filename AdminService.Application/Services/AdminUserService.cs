using AdminService.Application.DTOs;
using AdminService.Application.IClients;
using AdminService.Application.IServices;

namespace AdminService.Application.Services
{
	public class AdminUserService : IAdminUserService
	{
		private readonly IAuthServiceClient _authClient;

		public AdminUserService(IAuthServiceClient authClient)
		{
			_authClient = authClient;
		}

		public Task<List<AdminUserDTO>> GetAllUsersAsync()
			=> _authClient.GetAllUsersAsync();

		public Task<AdminUserDetailDTO> GetUserByIdAsync(Guid userId)
			=> _authClient.GetUserByIdAsync(userId);

		public Task DeactivateUserAsync(Guid userId)
			=> _authClient.DeactivateUserAsync(userId);

		public Task ActivateUserAsync(Guid userId)
			=> _authClient.ActivateUserAsync(userId);
	}
}
