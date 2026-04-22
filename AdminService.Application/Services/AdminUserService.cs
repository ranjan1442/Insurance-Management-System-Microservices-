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
	}
}
