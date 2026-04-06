using Microsoft.AspNetCore.Mvc;
using PolicyService.Application.DTOs;
using PolicyService.Application.Interfaces;

namespace PolicyService.Api.Controllers
{
    [Route("api/[controller]")]
    [ApiController]
    public class PremiumController : ControllerBase
    {
        private readonly IPremiumCalculationService _premiumService;

        public PremiumController(IPremiumCalculationService premiumService)
        {
            _premiumService = premiumService;
        }

        [HttpPost("health")]
        public IActionResult CalculateHealthPremium([FromBody] HealthPremiumDTO dto)
            => Ok(_premiumService.CalculateHealthPremium(dto));

        [HttpPost("car")]
        public IActionResult CalculateCarPremium([FromBody] CarPremiumDTO dto)
            => Ok(_premiumService.CalculateCarPremium(dto));

        [HttpPost("home")]
        public IActionResult CalculateHomePremium([FromBody] HomePremiumDTO dto)
            => Ok(_premiumService.CalculateHomePremium(dto));
    }
}
