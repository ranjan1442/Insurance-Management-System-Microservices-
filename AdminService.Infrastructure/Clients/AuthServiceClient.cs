using AdminService.Application.DTOs;
using AdminService.Application.IClients;
using Microsoft.AspNetCore.Http;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace AdminService.Infrastructure.Clients
{
	public class AuthServiceClient : IAuthServiceClient
	{
		private readonly HttpClient _httpClient;
		private readonly IHttpContextAccessor _httpContextAccessor;

		private static readonly JsonSerializerOptions JsonOptions = new()
		{
			PropertyNameCaseInsensitive = true
		};

		public AuthServiceClient(HttpClient httpClient, IHttpContextAccessor httpContextAccessor)
		{
			_httpClient = httpClient;
			_httpContextAccessor = httpContextAccessor;
		}

		// GET all customers
		public async Task<List<AdminUserDTO>> GetAllUsersAsync()
		{
			var request = BuildRequest(HttpMethod.Get, "/api/user/users");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<List<AdminUserDTO>>>(JsonOptions);
			return wrapper!.Data!;
		}
		// GET single user by ID
		public async Task<AdminUserDetailDTO> GetUserByIdAsync(Guid userId)
		{
			var request = BuildRequest(HttpMethod.Get, $"/api/user/users/{userId}");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);

			var wrapper = await response.Content.ReadFromJsonAsync<ApiResponseWrapper<AdminUserDetailDTO>>(JsonOptions);
			return wrapper!.Data!;
		}

		// PATCH deactivate user
		public async Task DeactivateUserAsync(Guid userId)
		{
			var request = BuildRequest(HttpMethod.Patch, $"/api/user/users/{userId}/deactivate");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);
		}

		// PATCH activate user
		public async Task ActivateUserAsync(Guid userId)
		{
			var request = BuildRequest(HttpMethod.Patch, $"/api/user/users/{userId}/activate");
			var response = await _httpClient.SendAsync(request);
			await EnsureSuccessAsync(response);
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
				HttpStatusCode.NotFound => new KeyNotFoundException(ExtractMessage(body, "User not found")),
				HttpStatusCode.BadRequest => new InvalidOperationException(ExtractMessage(body, "Bad request")),
				HttpStatusCode.Forbidden or HttpStatusCode.Unauthorized =>
					new UnauthorizedAccessException(ExtractMessage(body, "Access denied")),
				_ => new HttpRequestException($"AuthService returned {(int)response.StatusCode}: {body}")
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
