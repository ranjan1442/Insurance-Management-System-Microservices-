using PolicyService.Application.DTOs;

namespace PolicyService.Application.Interfaces
{
    public interface IPolicyService
    {
        Task<CreatePolicyResponseDTO> CreateHealthPolicyAsync(CreateHealthPolicyDTO dto, Guid userId);
        Task<CreatePolicyResponseDTO> CreateCarPolicyAsync(CreateCarPolicyDTO dto, Guid userId);
        Task<CreatePolicyResponseDTO> CreateHomePolicyAsync(CreateHomePolicyDTO dto, Guid userId);
        Task<List<UserPolicyResponseDTO>> GetUserPolicies(Guid userId);
        Task<PolicyDetailDTO> GetPolicyByIdAsync(Guid policyId, Guid userId);
        Task<List<PaymentHistoryDTO>> GetPaymentHistoryAsync(Guid policyId, Guid userId);
        Task<string> CancelPolicyAsync(Guid policyId, Guid userId);
        Task<CreatePolicyResponseDTO> RenewPolicyAsync(Guid policyId, Guid userId);
        Task<string> UpdatePolicyStatusAsync(Guid policyId, string status);
        Task<PagedResultDTO<AdminPolicyListDTO>> GetAllPoliciesAsync(AdminPolicyFilterDTO filter);
        Task<PolicyStatsDTO> GetPolicyStatsAsync();
        Task<PolicyDetailDTO> AdminGetPolicyByIdAsync(Guid policyId);
    }
}
