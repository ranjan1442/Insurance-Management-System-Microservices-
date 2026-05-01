using Microsoft.EntityFrameworkCore;

using PolicyService.Domain.Entities;
using PolicyService.Domain.Enums;
using PolicyService.Domain.IRepositories;
using PolicyService.Infrastructure.Persistence;

namespace PolicyService.Infrastructure.Repositories
{
    public class PolicyRepository : IPolicyRepository
    {
        private readonly PolicyDbContext _context;

        public PolicyRepository(PolicyDbContext context) => _context = context;

        public async Task<Policy?> GetByIdAsync(Guid policyId)
            => await _context.Policies
                .Include(p => p.CarPolicy)
                .Include(p => p.HomePolicy)
                .Include(p => p.HealthPolicy)
                .Include(p => p.Payments)
                .FirstOrDefaultAsync(p => p.PolicyId == policyId);

        // Full details including all navigations
        public async Task<Policy?> GetByIdWithDetailsAsync(Guid policyId)
            => await _context.Policies
                .Include(p => p.CarPolicy)
                .Include(p => p.HomePolicy)
                .Include(p => p.HealthPolicy)
                .Include(p => p.Payments)
                .FirstOrDefaultAsync(p => p.PolicyId == policyId);

        public async Task AddAsync(Policy policy)
            => await _context.Policies.AddAsync(policy);

        public Task UpdateAsync(Policy policy)
        {
            _context.Policies.Update(policy);
            return Task.CompletedTask;
        }

        public void Detach(Policy policy)
        {
            // Stop EF Core tracking this entity and all its owned navigations
            _context.Entry(policy).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
            if (policy.CarPolicy    != null) _context.Entry(policy.CarPolicy).State    = Microsoft.EntityFrameworkCore.EntityState.Detached;
            if (policy.HomePolicy   != null) _context.Entry(policy.HomePolicy).State   = Microsoft.EntityFrameworkCore.EntityState.Detached;
            if (policy.HealthPolicy != null) _context.Entry(policy.HealthPolicy).State = Microsoft.EntityFrameworkCore.EntityState.Detached;
        }

        public async Task AddPaymentAsync(Payment payment)
            => await _context.Payments.AddAsync(payment);

        public async Task SaveChangesAsync()
            => await _context.SaveChangesAsync();



        public async Task<List<Policy>> GetAllPoliciesOfUser(Guid userid)
        {
            return await _context.Policies
                .Where(x => x.UserId == userid)
                .ToListAsync();
        }

        public async Task<List<Payment>> GetPaymentsByPolicyIdAsync(Guid policyId)
        {
            return await _context.Payments
                .Where(p => p.PolicyId == policyId)
                .OrderByDescending(p => p.PaymentDate)
                .ToListAsync();
        }

        public async Task<List<Policy>> GetExpiredActivePoliciesAsync()
        {
            return await _context.Policies
                .Where(p => p.Status == PolicyStatus.Active
                         && p.EndDate != null
                         && p.EndDate < DateTime.UtcNow)
                .ToListAsync();
        }

        /// <summary>
        /// Returns all Active OR PendingPayment policies that still have a remaining balance.
        /// Used by the background service to reconcile statuses based on installment due dates.
        /// </summary>
        public async Task<List<Policy>> GetActivePoliciesWithRemainingBalanceAsync()
        {
            return await _context.Policies
                .Where(p => (p.Status == PolicyStatus.Active || p.Status == PolicyStatus.PendingPayment)
                         && p.StartDate != null
                         && p.PaidAmount < p.PremiumAmount)
                .ToListAsync();
        }

        public async Task<Payment?> GetPaymentByRazorpayOrderIdAsync(string razorpayOrderId)
            => await _context.Payments.FirstOrDefaultAsync(p => p.RazorpayOrderId == razorpayOrderId);

        public async Task<Payment?> GetPaymentByIdAsync(Guid paymentId)
            => await _context.Payments.FirstOrDefaultAsync(p => p.PaymentId == paymentId);

        public async Task<(List<Policy> Items, int TotalCount)> GetAllPoliciesFilteredAsync(
            string? status, string? policyType, Guid? userId,
            DateTime? fromDate, DateTime? toDate, int page, int pageSize)
        {
            var query = _context.Policies.AsQueryable();

            if (!string.IsNullOrEmpty(status) &&
                Enum.TryParse<PolicyStatus>(status, true, out var parsedStatus))
                query = query.Where(p => p.Status == parsedStatus);

            if (!string.IsNullOrEmpty(policyType) &&
                Enum.TryParse<PolicyType>(policyType, true, out var parsedType))
                query = query.Where(p => p.PolicyType == parsedType);

            if (userId.HasValue)
                query = query.Where(p => p.UserId == userId.Value);

            if (fromDate.HasValue)
                query = query.Where(p => p.CreatedAt >= fromDate.Value);

            if (toDate.HasValue)
                query = query.Where(p => p.CreatedAt <= toDate.Value);

            var totalCount = await query.CountAsync();
            var items = await query
                .OrderByDescending(p => p.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .ToListAsync();

            return (items, totalCount);
        }

        public async Task<List<Policy>> GetPolicyStatsAsync()
        {
            return await  _context.Policies.ToListAsync();
            
        }
    }
}
