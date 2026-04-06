using System;
using System.Collections.Generic;
using System.Text;
using PolicyService.Application.DTOs;
using PolicyService.Domain.Enums;

namespace PolicyService.Application.Interfaces
{
	public interface IPremiumCalculationService
	{
		PremiumResponseDTO CalculateHealthPremium(HealthPremiumDTO dto);
		PremiumResponseDTO CalculateCarPremium(CarPremiumDTO dto);
		PremiumResponseDTO CalculateHomePremium(HomePremiumDTO dto);
	}
}
