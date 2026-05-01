using AdminService.Application.DTOs;

namespace AdminService.Application.IServices
{
	public interface IAdminUserService
	{
		Task<List<AdminUserDTO>> GetAllUsersAsync();
		Task<AdminUserDetailDTO> GetUserByIdAsync(Guid userId);
		Task DeactivateUserAsync(Guid userId);
		Task ActivateUserAsync(Guid userId);
	}
}
