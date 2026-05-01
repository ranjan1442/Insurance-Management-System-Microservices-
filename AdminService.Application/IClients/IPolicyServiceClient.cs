using AdminService.Application.DTOs;

namespace AdminService.Application.IClients
{
	public interface IPolicyServiceClient
	{
		Task<PagedResultDTO<AdminPolicyListDTO>> GetAllPoliciesAsync(AdminPolicyFilterDTO filter);
		Task<AdminPolicyDetailDTO> GetPolicyByIdAsync(Guid policyId);
		Task<PolicyStatsDTO> GetPolicyStatsAsync();
		Task<PolicyCancelResponseDTO> CancelPolicyAsync(Guid policyId);
		Task<PolicyStatusResponseDTO> UpdatePolicyStatusAsync(Guid policyId, string status);
	}
}
