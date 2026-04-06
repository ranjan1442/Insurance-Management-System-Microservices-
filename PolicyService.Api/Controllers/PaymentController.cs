using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using PolicyService.Application.Interfaces;
using System.Security.Claims;

namespace PolicyService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    [Authorize]
    public class PaymentController : ControllerBase
    {
        private readonly IPolicyService _policyService;

        public PaymentController(IPolicyService policyService)
        {
            _policyService = policyService;
        }

        private Guid GetUserId() =>
            Guid.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);

        [HttpPost("{policyId}/pay")]
        public async Task<IActionResult> Pay(Guid policyId)
            => Ok(await _policyService.PayPolicyAsync(policyId, GetUserId()));

        [HttpGet("{policyId}/history")]
        public async Task<IActionResult> PaymentHistory(Guid policyId)
            => Ok(await _policyService.GetPaymentHistoryAsync(policyId, GetUserId()));
    }
}
