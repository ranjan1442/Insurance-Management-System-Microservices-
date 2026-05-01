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
        {
            try { return Ok(_premiumService.CalculateHealthPremium(dto)); }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPost("car")]
        public IActionResult CalculateCarPremium([FromBody] CarPremiumDTO dto)
        {
            try { return Ok(_premiumService.CalculateCarPremium(dto)); }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        }

        [HttpPost("home")]
        public IActionResult CalculateHomePremium([FromBody] HomePremiumDTO dto)
        {
            try { return Ok(_premiumService.CalculateHomePremium(dto)); }
            catch (ArgumentException ex) { return BadRequest(new { message = ex.Message }); }
        }
    }
}
