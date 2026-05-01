using AdminService.Application.DTOs;

namespace AdminService.Application.IClients
{
	public interface IAuthServiceClient
	{
		Task<List<AdminUserDTO>> GetAllUsersAsync();
		Task<AdminUserDetailDTO> GetUserByIdAsync(Guid userId);
		Task DeactivateUserAsync(Guid userId);
		Task ActivateUserAsync(Guid userId);
	}
}
