using PolicyService.Application.DTOs;
using PolicyService.Application.Interfaces;
using PolicyService.Domain.Enums;

namespace PolicyService.Application.Services
{
    public class PremiumCalculationService : IPremiumCalculationService
    {
        // CALCULATES HEALTH PREMIUM
        public PremiumResponseDTO CalculateHealthPremium(HealthPremiumDTO dto)
        {
            if (dto.Age <= 0) throw new ArgumentException("Invalid age");
            if (dto.HeightCm <= 0 || dto.WeightKg <= 0) throw new ArgumentException("Invalid height/weight");
            if (dto.CoverageAmount <= 0) throw new ArgumentException("Coverage must be greater than 0");

            decimal basePremium = GetBasePremium(dto.Age);
            decimal bmi = CalculateBMI(dto.HeightCm, dto.WeightKg);
            decimal riskFactor = 0;

            if (bmi < 18.5m || bmi > 30m) riskFactor += 0.10m;
            if (dto.IsSmoker) riskFactor += 0.20m;
            if (dto.HasChronicDisease) riskFactor += 0.25m;

            decimal annualPremium = basePremium + (basePremium * riskFactor);
            annualPremium *= (dto.CoverageAmount / 500000m);

            return new PremiumResponseDTO
            {
                AnnualPremium = Math.Round(annualPremium, 2),
                MonthlyPremium = Math.Round(annualPremium / 12, 2),
                QuarterlyPremium = Math.Round(annualPremium / 4, 2),
                CoverageAmount = dto.CoverageAmount,
                PolicyDurationMonths = 12,
                WaitingPeriodDays = 30,
                Message = "Health premium calculated successfully"
            };
        }

        // CALCULATES CAR PREMIUM
        public PremiumResponseDTO CalculateCarPremium(CarPremiumDTO dto)
        {
            if (dto.CarValue <= 0) throw new ArgumentException("CarValue must be greater than 0");
            if (dto.CarAge < 0) throw new ArgumentException("CarAge must be 0 or more");
            if (dto.NoClaimBonusPercentage < 0 || dto.NoClaimBonusPercentage > 50)
                throw new ArgumentException("NoClaimBonusPercentage must be between 0 and 50");

            decimal premium = dto.CarValue * 0.02m;

            if (dto.CarAge > 5) premium -= premium * 0.10m;

            premium += dto.FuelType switch
            {
                FuelType.Diesel => 1000,
                FuelType.Petrol => 500,
                FuelType.Electric => 200,
                _ => 0
            };

            premium += dto.CityTier switch
            {
                CityTier.Tier1 => 1500,
                CityTier.Tier2 => 800,
                CityTier.Tier3 => 300,
                _ => 0
            };

            if (dto.NoClaimBonusPercentage > 0)
                premium -= premium * (dto.NoClaimBonusPercentage / 100m);

            if (dto.HasZeroDepCover) premium += 2000;

            premium = Math.Round(premium, 2);

            return new PremiumResponseDTO
            {
                AnnualPremium = premium,
                MonthlyPremium = Math.Round(premium / 12, 2),
                QuarterlyPremium = Math.Round(premium / 4, 2),
                CoverageAmount = dto.CarValue,
                PolicyDurationMonths = 12,
                WaitingPeriodDays = 0,
                Message = "Car premium calculated successfully"
            };
        }

        // CALCULATES HOME PREMIUM
        public PremiumResponseDTO CalculateHomePremium(HomePremiumDTO dto)
        {
            if (dto.HouseCost <= 0) throw new ArgumentException("HouseCost must be greater than 0");

            decimal premium = dto.HouseCost * 0.01m;

            if (dto.Floors > 1) premium += (dto.Floors - 1) * 500;
            if (dto.HasFireSafety) premium -= premium * 0.05m;
            if (dto.HasSecuritySystem) premium -= premium * 0.03m;

            premium = Math.Round(premium, 2);

            return new PremiumResponseDTO
            {
                AnnualPremium = premium,
                MonthlyPremium = Math.Round(premium / 12, 2),
                QuarterlyPremium = Math.Round(premium / 4, 2),
                CoverageAmount = dto.HouseCost,
                PolicyDurationMonths = 12,
                WaitingPeriodDays = 0,
                Message = "Home premium calculated successfully"
            };
        }

        private decimal CalculateBMI(decimal heightCm, decimal weightKg)
        {
            decimal heightM = heightCm / 100;
            return weightKg / (heightM * heightM);
        }

        private decimal GetBasePremium(int age) => age switch
        {
            < 25 => 3000,
            < 35 => 4000,
            < 45 => 5500,
            < 60 => 7500,
            _ => 10000
        };
    }
}
