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
            // Business rule guards — these run even if [ApiController] model validation is bypassed
            if (dto.Age < 18 || dto.Age > 80)
                throw new ArgumentException("Age must be between 18 and 80 to be eligible for health insurance.");
            if (dto.HeightCm < 50 || dto.HeightCm > 250)
                throw new ArgumentException("Height must be between 50 and 250 cm.");
            if (dto.WeightKg < 20 || dto.WeightKg > 300)
                throw new ArgumentException("Weight must be between 20 and 300 kg.");
            if (dto.CoverageAmount < 100000 || dto.CoverageAmount > 50000000)
                throw new ArgumentException("Coverage amount must be between ₹1,00,000 and ₹5,00,00,000.");

            // BMI sanity check — catches contradictory height/weight combos
            decimal bmi = CalculateBMI(dto.HeightCm, dto.WeightKg);
            if (bmi < 10 || bmi > 60)
                throw new ArgumentException("The provided height and weight combination results in an invalid BMI. Please check your values.");

            decimal basePremium = GetBasePremium(dto.Age);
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
            if (dto.CarValue < 50000 || dto.CarValue > 50000000)
                throw new ArgumentException("Car value must be between ₹50,000 and ₹5,00,00,000.");
            if (dto.CarAge < 0 || dto.CarAge > 30)
                throw new ArgumentException("Car age must be between 0 and 30 years.");
            if (dto.NoClaimBonusPercentage < 0 || dto.NoClaimBonusPercentage > 50)
                throw new ArgumentException("No-claim bonus must be between 0 and 50.");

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
            if (dto.HouseCost < 100000 || dto.HouseCost > 500000000)
                throw new ArgumentException("House cost must be between ₹1,00,000 and ₹50,00,00,000.");
            if (dto.Floors < 1 || dto.Floors > 50)
                throw new ArgumentException("Floors must be between 1 and 50.");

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
