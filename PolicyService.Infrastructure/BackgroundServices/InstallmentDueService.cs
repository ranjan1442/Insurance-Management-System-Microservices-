using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using PolicyService.Domain.Enums;
using PolicyService.Domain.IRepositories;

namespace PolicyService.Infrastructure.BackgroundServices
{
    /// <summary>
    /// Runs daily. For every Active policy that still has a remaining balance,
    /// calculates the next installment due date. If today >= that date,
    /// flips the status to PendingPayment so the customer is prompted to pay.
    /// </summary>
    public class InstallmentDueService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<InstallmentDueService> _logger;
        private readonly TimeSpan _interval = TimeSpan.FromDays(1);

        public InstallmentDueService(IServiceScopeFactory scopeFactory, ILogger<InstallmentDueService> logger)
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            _logger.LogInformation("Installment Due Service started.");

            // Run immediately on startup to fix any policies stuck in wrong status
            await CheckInstallmentsDueAsync();

            while (!stoppingToken.IsCancellationRequested)
            {
                await Task.Delay(_interval, stoppingToken);
                await CheckInstallmentsDueAsync();
            }
        }

        private async Task CheckInstallmentsDueAsync()
        {
            try
            {
                using var scope = _scopeFactory.CreateScope();
                var repo = scope.ServiceProvider.GetRequiredService<IPolicyRepository>();

                var policies = await repo.GetActivePoliciesWithRemainingBalanceAsync();
                if (policies.Count == 0) return;

                var today = DateTime.UtcNow.Date;
                int toPending = 0;
                int toActive = 0;

                foreach (var policy in policies)
                {
                    var nextDue = CalculateNextDueDate(
                        policy.StartDate!.Value,
                        policy.PaidAmount,
                        policy.PremiumAmount,
                        policy.PremiumFrequency);

                    if (today >= nextDue.Date && policy.Status == PolicyStatus.Active)
                    {
                        // Installment is now due — prompt customer to pay
                        policy.Status = PolicyStatus.PendingPayment;
                        await repo.UpdateAsync(policy);
                        toPending++;
                    }
                    else if (today < nextDue.Date && policy.Status == PolicyStatus.PendingPayment)
                    {
                        // Next installment not due yet — customer paid on time, restore Active
                        policy.Status = PolicyStatus.Active;
                        await repo.UpdateAsync(policy);
                        toActive++;
                    }
                }

                if (toPending > 0 || toActive > 0)
                {
                    await repo.SaveChangesAsync();
                    _logger.LogInformation(
                        "{ToPending} policies → PendingPayment, {ToActive} policies → Active.",
                        toPending, toActive);
                }
            }
            catch (Exception ex)
            {
                _logger.LogError(ex, "Error in InstallmentDueService.");
            }
        }

        private static decimal GetInstallmentAmount(decimal totalPremium, PremiumFrequency frequency) =>
            frequency switch
            {
                PremiumFrequency.Monthly   => Math.Round(totalPremium / 12, 2),
                PremiumFrequency.Quarterly => Math.Round(totalPremium / 4, 2),
                PremiumFrequency.Yearly    => totalPremium,
                _ => totalPremium
            };

        private static DateTime CalculateNextDueDate(DateTime startDate, decimal paidAmount, decimal totalPremium, PremiumFrequency frequency)
        {
            var installment = GetInstallmentAmount(totalPremium, frequency);
            if (installment <= 0) return DateTime.MaxValue;

            var installmentsPaid = (int)Math.Floor(paidAmount / installment);

            return frequency switch
            {
                PremiumFrequency.Monthly   => startDate.AddMonths(installmentsPaid),
                PremiumFrequency.Quarterly => startDate.AddMonths(installmentsPaid * 3),
                PremiumFrequency.Yearly    => startDate.AddYears(installmentsPaid),
                _ => DateTime.MaxValue
            };
        }
    }
}
