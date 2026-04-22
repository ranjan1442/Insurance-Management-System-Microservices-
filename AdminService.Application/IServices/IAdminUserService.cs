using AdminService.Application.DTOs;

namespace AdminService.Application.IServices
{
	public interface IAdminUserService
	{
		Task<List<AdminUserDTO>> GetAllUsersAsync();
	}
}
