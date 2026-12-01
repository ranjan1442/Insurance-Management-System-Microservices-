using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyService.Application.DTOs;
using PolicyService.Application.Interfaces;
using System.Security.Claims;

namespace PolicyService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PolicyController : ControllerBase
    {
        private readonly IPolicyService _policyService;

        public PolicyController(IPolicyService policyService)
        {
            _policyService = policyService;
        }

        private Guid GetUserId() =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost("health")]
        public async Task<IActionResult> CreateHealthPolicy([FromBody] CreateHealthPolicyDTO dto)
            => Ok(await _policyService.CreateHealthPolicyAsync(dto, GetUserId()));

        [HttpPost("car")]
        public async Task<IActionResult> CreateCarPolicy([FromBody] CreateCarPolicyDTO dto)
            => Ok(await _policyService.CreateCarPolicyAsync(dto, GetUserId()));

        [HttpPost("home")]
        public async Task<IActionResult> CreateHomePolicy([FromBody] CreateHomePolicyDTO dto)
            => Ok(await _policyService.CreateHomePolicyAsync(dto, GetUserId()));

        [HttpGet("my-policies")]
        public async Task<IActionResult> MyPolicies()
            => Ok(await _policyService.GetUserPolicies(GetUserId()));

        [HttpGet("{id}")]
        public async Task<IActionResult> GetPolicyById(Guid id)
            => Ok(await _policyService.GetPolicyByIdAsync(id, GetUserId()));

        [HttpPost("{id}/cancel")]
        public async Task<IActionResult> CancelPolicy(Guid id)
        {
            var result = await _policyService.CancelPolicyAsync(id, GetUserId());
            return Ok(new { message = result });
        }

        [HttpPost("{id}/renew")]
        public async Task<IActionResult> RenewPolicy(Guid id)
        {
            var result = await _policyService.RenewPolicyAsync(id, GetUserId());
            return Ok(result);
        }
    }
}
