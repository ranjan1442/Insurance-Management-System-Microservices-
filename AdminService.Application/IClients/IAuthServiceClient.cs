using AdminService.Application.DTOs;

namespace AdminService.Application.IClients
{
	public interface IAuthServiceClient
	{
		Task<List<AdminUserDTO>> GetAllUsersAsync();
	}
}
