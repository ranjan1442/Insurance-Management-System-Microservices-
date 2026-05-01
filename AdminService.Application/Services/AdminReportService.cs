using AdminService.Application.DTOs;
using AdminService.Application.IClients;
using AdminService.Application.IServices;

namespace AdminService.Application.Services
{
	public class AdminReportService : IAdminReportService
	{
		private readonly IClaimServiceClient _claimClient;
		private readonly IPolicyServiceClient _policyClient;
		private readonly IAuthServiceClient _authClient;

		public AdminReportService(
			IClaimServiceClient claimClient,
			IPolicyServiceClient policyClient,
			IAuthServiceClient authClient)
		{
			_claimClient = claimClient;
			_policyClient = policyClient;
			_authClient = authClient;
		}

		/// <summary>
		/// Combined dashboard — fetches stats from all three services in parallel
		/// </summary>
		public async Task<DashboardDTO> GetDashboardAsync()
	{
		// Run stats calls in parallel — user count is best-effort
		var claimStatsTask = _claimClient.GetClaimStatsAsync();
		var policyStatsTask = _policyClient.GetPolicyStatsAsync();
		var usersTask = _authClient.GetAllUsersAsync();

		// Wait for stats — don't fail dashboard if user count fails
		await Task.WhenAll(claimStatsTask, policyStatsTask);

		int totalUsers = 0;
		try
		{
			await usersTask;
			totalUsers = usersTask.Result.Count;
		}
		catch
		{
			// User count failed — show 0, don't break dashboard
			totalUsers = 0;
		}

		return new DashboardDTO
		{
			TotalUsers = totalUsers,
			PolicyStats = policyStatsTask.Result,
			ClaimStats = claimStatsTask.Result
		};
	}

		public Task<ClaimStatsDTO> GetClaimStatsAsync()
			=> _claimClient.GetClaimStatsAsync();

		public Task<PolicyStatsDTO> GetPolicyStatsAsync()
			=> _policyClient.GetPolicyStatsAsync();
	}
}
