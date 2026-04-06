using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PolicyService.Domain.Enums;
using PolicyService.Domain.IRepositories;

namespace PolicyService.Infrastructure.BackgroundServices
{
    /// <summary>
    /// Runs every hour, finds Active policies whose EndDate has passed,
    /// and marks them as Expired automatically.
    /// </summary>
    public class PolicyExpiryService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<PolicyExpiryService> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromDays(1);

        public PolicyExpiryService(IServiceScopeFactory scopeFactory, ILogger<PolicyExpiryService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Policy Expiry Service started.");

            while (!stoppingToken.IsCancellationRequested)
            {
                await ExpirePoliciesAsync();
                await Task.Delay(_interval, stoppingToken);
            }
        }

        private async Task ExpirePoliciesAsync()
        {
            try
            {
                // Use a new scope since IPolicyRepository is scoped
                using var scope = _scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IPolicyRepository>();

                var expiredPolicies = await repo.GetExpiredActivePoliciesAsync();

                if (expiredPolicies.Count == 0) return;

                foreach (var policy in expiredPolicies)
                {
                    policy.Status = PolicyStatus.Expired;
                    await repo.UpdateAsync(policy);
                }

                await repo.SaveChangesAsync();
                _logger.LogInformation("{Count} policies marked as Expired.", expiredPolicies.Count);
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error occurred while expiring policies.");
            }
        }
    }
}
