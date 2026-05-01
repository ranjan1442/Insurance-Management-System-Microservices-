
using PolicyService.Domain.Entities;

namespace PolicyService.Domain.IRepositories
{
    public interface IPolicyRepository
    {
        Task<Policy?> GetByIdAsync(Guid policyId);
        Task<Policy?> GetByIdWithDetailsAsync(Guid policyId);
        Task AddAsync(Policy policy);
        Task UpdateAsync(Policy policy);
        void Detach(Policy policy);
        Task AddPaymentAsync(Payment payment);
        Task SaveChangesAsync();
        Task<List<Policy>> GetAllPoliciesOfUser(Guid userId);
        Task<List<Payment>> GetPaymentsByPolicyIdAsync(Guid policyId);
        Task<List<Policy>> GetExpiredActivePoliciesAsync();
        Task<List<Policy>> GetActivePoliciesWithRemainingBalanceAsync();
        Task<Payment?> GetPaymentByRazorpayOrderIdAsync(string razorpayOrderId);
        Task<Payment?> GetPaymentByIdAsync(Guid paymentId);
        Task<(List<Policy> Items, int TotalCount)> GetAllPoliciesFilteredAsync(
            string? status, string? policyType, Guid? userId,
            DateTime? fromDate, DateTime? toDate, int page, int pageSize);
		Task<List<Policy>> GetPolicyStatsAsync();
    }
}
