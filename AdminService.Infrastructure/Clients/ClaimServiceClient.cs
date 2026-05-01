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
	public class ClaimServiceClient : IClaimServiceClient
	{
		private readonly HttpClient _httpClient;
		private readonly IHttpContextAccessor _httpContextAccessor;

		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			PropertyNameCaseInsensitive = true
		};

		public ClaimServiceClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
		{
			_httpClient = httpClient;
			_httpContextAccessor = httpContextAccessor;
		}

		public async Task<PagedResultDTO<AdminClaimListDTO>> GetAllClaimsAsync(AdminClaimFilterDTO filter)
		{
			var query = new StringBuilder("/api/admin/claims?");
			if (!string.IsNullOrWhiteSpace(filter.Status)) query.Append($"status={filter.Status}&");
			if (filter.UserId.HasValue) query.Append($"userId={filter.UserId}&");
			if (filter.FromDate.HasValue) query.Append($"fromDate={filter.FromDate:O}&");
			if (filter.ToDate.HasValue) query.Append($"toDate={filter.ToDate:O}&");
			query.Append($"page={filter.Page}&pageSize={filter.PageSize}");

			var request = BuildRequest(HttpMethod.Get, query.ToString());
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<PagedResultDTO<AdminClaimListDTO>>>(JsonOptions);
			return wrapper!.Data!;
		}

		public async Task<AdminClaimDetailDTO> GetClaimByIdAsync(Guid claimId)
		{
			var request = BuildRequest(HttpMethod.Get, $"/api/admin/claims/{claimId}");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<AdminClaimDetailDTO>>(JsonOptions);
			return wrapper!.Data!;
		}

		public async Task<List<AdminClaimDocumentDTO>> GetDocumentsByClaimIdAsync(Guid claimId)
		{
			var request = BuildRequest(HttpMethod.Get, $"/api/admin/claims/{claimId}/documents");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<List<AdminClaimDocumentDTO>>>(JsonOptions);
			return wrapper!.Data!;
		}

		public async Task<ClaimStatsDTO> GetClaimStatsAsync()
		{
			var request = BuildRequest(HttpMethod.Get, "/api/admin/claims/stats");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<ClaimStatsDTO>>(JsonOptions);
			return wrapper!.Data!;
		}



		public async Task<(Stream Stream, string FileName, string ContentType)> DownloadDocumentsAsync(Guid claimId)
		{
			var request = BuildRequest(HttpMethod.Get, $"/api/admin/claims/{claimId}/documents/download");

			// ResponseHeadersRead = start reading as soon as headers arrive, don't buffer the whole file
			var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
			await EnsureSuccessAsync(response);

			// Extract filename from Content-Disposition header: attachment; filename="claim_xxx.zip"
			var contentDisposition = response.Content.Headers.ContentDisposition;
			var fileName = contentDisposition?.FileNameStar
				?? contentDisposition?.FileName
				?? $"claim_{claimId}_documents";

			// Strip surrounding quotes if present
			fileName = fileName.Trim('"');

			var contentType = response.Content.Headers.ContentType?.MediaType
				?? "application/octet-stream";

			var stream = await response.Content.ReadAsStreamAsync();
			return (stream, fileName, contentType);
		}




		public async Task<(Stream Stream, string FileName, string ContentType)> ViewDocumentAsync(Guid claimId, Guid documentId)
		{
			var request = BuildRequest(HttpMethod.Get, $"/api/admin/claims/{claimId}/documents/{documentId}/view");
			var response = await _httpClient.SendAsync(request, HttpCompletionOption.ResponseHeadersRead);
			await EnsureSuccessAsync(response);

			var contentDisposition = response.Content.Headers.ContentDisposition;
			var fileName = contentDisposition?.FileNameStar ?? contentDisposition?.FileName ?? "document";
			fileName = fileName.Trim('"');
			var contentType = response.Content.Headers.ContentType?.MediaType ?? "application/octet-stream";
			var stream = await response.Content.ReadAsStreamAsync();
			return (stream, fileName, contentType);
		}

		public async Task<ClaimActionResponseDTO> StartReviewAsync(Guid claimId, string adminId)
		{
			var request = BuildRequest(HttpMethod.Post, $"/api/admin/claims/{claimId}/review", adminId);
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<ClaimActionResponseDTO>>(JsonOptions);
			return wrapper!.Data!;
		}

		public async Task<ClaimActionResponseDTO> ApproveClaimAsync(Guid claimId, string adminId)
		{
			var request = BuildRequest(HttpMethod.Post, $"/api/admin/claims/{claimId}/approve", adminId);
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<ClaimActionResponseDTO>>(JsonOptions);
			return wrapper!.Data!;
		}

		public async Task<ClaimActionResponseDTO> RejectClaimAsync(Guid claimId, string adminId, string rejectionReason)
		{
			var request = BuildRequest(HttpMethod.Post, $"/api/admin/claims/{claimId}/reject", adminId);
			request.Content = JsonContent.Create(new { RejectionReason = rejectionReason });
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<ClaimActionResponseDTO>>(JsonOptions);
			return wrapper!.Data!;
		}

		public async Task<ClaimActionResponseDTO> CloseClaimAsync(Guid claimId, string adminId)
		{
			var request = BuildRequest(HttpMethod.Post, $"/api/admin/claims/{claimId}/close", adminId);
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<ClaimActionResponseDTO>>(JsonOptions);
			return wrapper!.Data!;
		}

		// ── Helpers ──────────────────────────────────────────────────────────

		/// <summary>
		/// Builds every outgoing request with:
		/// - Authorization: Bearer {token} — forwarded from the incoming admin request
		/// - X-Admin-Id header — for action methods that need to track who acted
		/// </summary>
		private HttpRequestMessage BuildRequest(HttpMethod method, string url, string? adminId = null)
		{
			var request = new HttpRequestMessage(method, url);

			// Forward the JWT token from the incoming request to ClaimService
			var token = _httpContextAccessor.HttpContext?.Request.Headers["Authorization"]
				.ToString().Replace("Bearer ", "");

			if (!string.IsNullOrWhiteSpace(token))
				request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);

			if (!string.IsNullOrWhiteSpace(adminId))
				request.Headers.Add("X-Admin-Id", adminId);

			return request;
		}

		private static async Task EnsureSuccessAsync(HttpResponseMessage response)
		{
			if (response.IsSuccessStatusCode) return;

			var body = await response.Content.ReadAsStringAsync();

			throw response.StatusCode switch
			{
				HttpStatusCode.NotFound => new KeyNotFoundException(ExtractMessage(body, "Claim not found")),
				HttpStatusCode.BadRequest => new InvalidOperationException(ExtractMessage(body, "Bad request")),
				HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized =>
					new UnauthorizedAccessException(ExtractMessage(body, "Access denied")),
				_ => new HttpRequestException($"ClaimService returned {(int)response.StatusCode}: {body}")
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

	internal class ApiResponseWrapper<T>
	{
		public bool Success { get; set; }
		public T? Data { get; set; }
		public string? Message { get; set; }
	}
}
