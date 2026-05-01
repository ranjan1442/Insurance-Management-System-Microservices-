using AdminService.Application.DTOs;
using AdminService.Application.IClients;
using AdminService.Application.IServices;

namespace AdminService.Application.Services
{
	public class AdminPolicyService : IAdminPolicyService
	{
		private readonly IPolicyServiceClient _policyClient;

		public AdminPolicyService(IPolicyServiceClient policyClient)
		{
			_policyClient = policyClient;
		}

		public Task<PagedResultDTO<AdminPolicyListDTO>> GetAllPoliciesAsync(AdminPolicyFilterDTO filter)
			=> _policyClient.GetAllPoliciesAsync(filter);

		public Task<AdminPolicyDetailDTO> GetPolicyByIdAsync(Guid policyId)
			=> _policyClient.GetPolicyByIdAsync(policyId);

		public Task<PolicyStatsDTO> GetPolicyStatsAsync()
			=> _policyClient.GetPolicyStatsAsync();

		public Task<PolicyCancelResponseDTO> CancelPolicyAsync(Guid policyId)
			=> _policyClient.CancelPolicyAsync(policyId);

		public Task<PolicyStatusResponseDTO> UpdatePolicyStatusAsync(Guid policyId, string status)
			=> _policyClient.UpdatePolicyStatusAsync(policyId, status);
	}
}
