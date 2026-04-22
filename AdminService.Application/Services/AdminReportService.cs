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
			// Run all three calls in parallel — no need to wait for each one sequentially
			var claimStatsTask = _claimClient.GetClaimStatsAsync();
			var policyStatsTask = _policyClient.GetPolicyStatsAsync();
			var usersTask = _authClient.GetAllUsersAsync();

			await Task.WhenAll(claimStatsTask, policyStatsTask, usersTask);

			return new DashboardDTO
			{
				TotalUsers = usersTask.Result.Count,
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
