using AdminService.Application.DTOs;
using AdminService.Application.IClients;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;

namespace AdminService.Infrastructure.Clients
{
	public class PolicyServiceClient : IPolicyServiceClient
	{
		private readonly HttpClient _httpClient;
		private readonly IHttpContextAccessor _httpContextAccessor;

		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			PropertyNameCaseInsensitive = true
		};

		public PolicyServiceClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
		{
			_httpClient = httpClient;
			_httpContextAccessor = httpContextAccessor;
		}

		public async Task<PagedResultDTO<AdminPolicyListDTO>> GetAllPoliciesAsync(AdminPolicyFilterDTO filter)
		{
			var query = new StringBuilder("/api/admin/policies?");
			if (!string.IsNullOrWhiteSpace(filter.Status)) query.Append($"status={filter.Status}&");
			if (!string.IsNullOrWhiteSpace(filter.PolicyType)) query.Append($"policyType={filter.PolicyType}&");
			if (filter.UserId.HasValue) query.Append($"userId={filter.UserId}&");
			if (filter.FromDate.HasValue) query.Append($"fromDate={filter.FromDate:O}&");
			if (filter.ToDate.HasValue) query.Append($"toDate={filter.ToDate:O}&");
			query.Append($"page={filter.Page}&pageSize={filter.PageSize}");

			var request = BuildRequest(HttpMethod.Get, query.ToString());
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var result = await response.Content.ReadFromJsonAsync<PagedResultDTO<AdminPolicyListDTO>>(JsonOptions);
			return result!;
		}

		public async Task<AdminPolicyDetailDTO> GetPolicyByIdAsync(Guid policyId)
		{
			var request = BuildRequest(HttpMethod.Get, $"/api/admin/policies/{policyId}");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			// PolicyService returns raw DTO — wrap it to match AdminApiResponse shape
			var result = await response.Content.ReadFromJsonAsync<AdminPolicyDetailDTO>(JsonOptions);
			return result!;
		}

		public async Task<PolicyStatsDTO> GetPolicyStatsAsync()
		{
			var request = BuildRequest(HttpMethod.Get, "/api/admin/stats");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var result = await response.Content.ReadFromJsonAsync<PolicyStatsDTO>(JsonOptions);
			return result!;
		}

		public async Task<PolicyCancelResponseDTO> CancelPolicyAsync(Guid policyId)
		{
			var request = BuildRequest(HttpMethod.Post, $"/api/admin/policies/{policyId}/cancel");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var result = await response.Content.ReadFromJsonAsync<PolicyCancelResponseDTO>(JsonOptions);
			return result!;
		}

		public async Task<PolicyStatusResponseDTO> UpdatePolicyStatusAsync(Guid policyId, string status)
		{
			var request = BuildRequest(HttpMethod.Patch, $"/api/admin/policies/{policyId}/status");
			request.Content = JsonContent.Create(new { Status = status });
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			return new PolicyStatusResponseDTO
			{
				PolicyId = policyId,
				Status = status,
				Message = $"Policy status updated to '{status}' successfully"
			};
		}

		private HttpRequestMessage BuildRequest(HttpMethod method, string url)
		{
			var request = new HttpRequestMessage(method, url);

			var token = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"]
				.ToString().Replace("Bearer ", "");

			if (!string.IsNullOrWhiteSpace(token))
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

			return request;
		}

		private static async Task EnsureSuccessAsync(HttpResponseMessage response)
		{
			if (response.IsSuccessStatusCode) return;

			var body = await response.Content.ReadAsStringAsync();

			throw response.StatusCode switch
			{
				HttpStatusCode.NotFound => new KeyNotFoundException(ExtractMessage(body, "Policy not found")),
				HttpStatusCode.BadRequest => new InvalidOperationException(ExtractMessage(body, "Bad request")),
				HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized =>
					new UnauthorizedAccessException(ExtractMessage(body, "Access denied")),
				_ => new HttpRequestException($"PolicyService returned {(int)response.StatusCode}: {body}")
			};
		}

		private static string ExtractMessage(string json, string fallback)
		{
			try
			{
				var doc = JsonDocument.Parse(json);
				if (doc.RootElement.TryGetProperty("message", out var msg))
					return msg.GetString() ?? fallback;
			}
			catch { }
			return fallback;
		}
	}
}
