using PolicyService.Application.DTOs;
using PolicyService.Domain.Entities;
using PolicyService.Domain.Enums;
using PolicyService.Domain.IRepositories;
using PolicyService.Application.Interfaces;

namespace PolicyService.Application.Services
{
   

    public class PolicyService : IPolicyService
    {
        private readonly IPolicyRepository _policyRepository;
        private readonly IPremiumCalculationService _premiumService;

        public PolicyService(IPolicyRepository policyRepository, IPremiumCalculationService premiumService)
        {
            _policyRepository = policyRepository;
            _premiumService = premiumService;
        }

   


        //-----------------------------------CREATE HEALTH POLICY--------------------------------
        public async Task<CreatePolicyResponseDTO> CreateHealthPolicyAsync(CreateHealthPolicyDTO dto, Guid userId)
        {
            // Step 1: Map DTO → HealthPremiumDTO and calculate premium
            var premiumResult = _premiumService.CalculateHealthPremium(new HealthPremiumDTO
            {
                Age = dto.Age,
                HeightCm = dto.HeightCm,
                WeightKg = dto.WeightKg,
                IsSmoker = dto.IsSmoker,
                HasChronicDisease = dto.HasChronicDisease,
                CoverageAmount = dto.CoverageAmount
            });

            // Step 2: Create Policy + HealthPolicy in a transaction
            var policyId = Guid.NewGuid();

            var policy = new Policy
            {
                PolicyId = policyId,
                UserId = userId,
                PolicyType = PolicyType.Health,
                PremiumAmount = premiumResult.AnnualPremium,
            
                PaidAmount = 0,
                PremiumFrequency = dto.PremiumFrequency,
                Status = PolicyStatus.Draft,
           
                HealthPolicy = new HealthPolicy
                {
                    HealthPolicyId = Guid.NewGuid(),
                    PolicyId = policyId,
                    Age = dto.Age,
                    HeightCm = dto.HeightCm,
                    WeightKg = dto.WeightKg,
                    IsSmoker = dto.IsSmoker,
                    HasChronicDisease = dto.HasChronicDisease,
                    CoverageAmount = dto.CoverageAmount
                }
            };

            await _policyRepository.AddAsync(policy);
            await _policyRepository.SaveChangesAsync();

            return new CreatePolicyResponseDTO
            {
                PolicyId = policyId,
                Status = PolicyStatus.Draft.ToString(),
                AnnualPremium=premiumResult.AnnualPremium,
                Message = "Health policy created successfully. Proceed to payment."
            };
        }

        //------------------------------COMPLETED HEALTH POLICY------------------------------------





		// ----------------------------CREATE CAR POLICY----------------------
		public async Task<CreatePolicyResponseDTO> CreateCarPolicyAsync(CreateCarPolicyDTO dto, Guid userId)
        {

            PremiumResponseDTO premiumDTO = _premiumService.CalculateCarPremium(new CarPremiumDTO
            {
                CarValue=dto.CarValue,
                CarAge = dto.CarAge,
                FuelType = dto.FuelType,
                CityTier=dto.CityTier,
                NoClaimBonusPercentage=dto.NoClaimBonusPercentage,
                HasZeroDepCover=dto.HasZeroDepCover
            });


            var policyId = Guid.NewGuid();
            var policy = new Policy
            {
                PolicyId = policyId,
                UserId=userId,
                PolicyType=PolicyType.Car,
                PremiumAmount=premiumDTO.AnnualPremium,
                PremiumFrequency=dto.PremiumFrequency,
                Status=PolicyStatus.Draft,
               
                CarPolicy = new CarPolicy
                {
                    PolicyId=policyId,
                    CarPolicyId=Guid.NewGuid(),
                    CarModel=dto.CarModel,
                    Color=dto.Color,
                    VIN=dto.VIN,
                    Year=dto.Year
                }
            };

            await _policyRepository.AddAsync(policy);
            await _policyRepository.SaveChangesAsync();

            return new CreatePolicyResponseDTO
            {
                PolicyId = policyId,
                Status = PolicyStatus.Draft.ToString(),
                AnnualPremium = premiumDTO.AnnualPremium,
                Message = "Health policy created successfully. Proceed to payment."
            };
		}






        // ----------------------------PAY POLICY--------------------
		public async Task<PaymentResponseDTO> PayPolicyAsync(Guid policyId, Guid userId)
        {
            var policy = await _policyRepository.GetByIdAsync(policyId)
                ?? throw new KeyNotFoundException("Policy not found");

            if (policy.UserId != userId)
                throw new UnauthorizedAccessException("You are not authorized to pay for this policy");

            if (policy.Status == PolicyStatus.Cancelled)
                throw new InvalidOperationException("Cannot pay for a cancelled policy");

            // Check if fully paid
            var remainingAmount = policy.PremiumAmount - policy.PaidAmount;
            if (remainingAmount <= 0)
                throw new InvalidOperationException("Policy is already fully paid");

            // Calculate installment amount
            var installment = GetInstallmentAmount(policy.PremiumAmount, policy.PremiumFrequency);

            // Don't overpay
            var amountToPay = Math.Min(installment, remainingAmount);

            // Create payment record
            var payment = new Payment
            {
                PaymentId = Guid.NewGuid(),
                PolicyId = policyId,
                Amount = amountToPay,
                PaymentDate = DateTime.UtcNow,
                Status = "Success",
                TransactionId = Guid.NewGuid().ToString("N").ToUpper()
            };

            // Update policy
            policy.PaidAmount += amountToPay;

            if (policy.Status == PolicyStatus.Draft)
            {
                policy.Status = PolicyStatus.Active;
                policy.StartDate = DateTime.UtcNow;
                policy.EndDate = DateTime.UtcNow.AddYears(1);
            }

            await _policyRepository.AddPaymentAsync(payment);
            await _policyRepository.UpdateAsync(policy);
            await _policyRepository.SaveChangesAsync();

            return new PaymentResponseDTO
            {
                PolicyId = policyId,
                PaidThisTime = amountToPay,
                TotalPaid = policy.PaidAmount,
                RemainingAmount = policy.PremiumAmount - policy.PaidAmount,
                PolicyStatus = policy.Status.ToString(),
                Message = "Payment successful"
            };
        }


        //-----------COMPLETED PAY POLICY----------------


        //GET INSTALLMENT AMOUNT
        private decimal GetInstallmentAmount(decimal totalPremium, PremiumFrequency frequency) =>
            frequency switch
            {
                PremiumFrequency.Monthly => Math.Round(totalPremium / 12, 2),
                PremiumFrequency.Quarterly => Math.Round(totalPremium / 4, 2),
                PremiumFrequency.Yearly => totalPremium,
                _ => throw new ArgumentException("Invalid frequency")
            };








		//GET ALL POLICIES OF USER
		public async Task<List<UserPolicyResponseDTO>> GetUserPolicies(Guid userId)
		{
			var policies = await _policyRepository.GetAllPoliciesOfUser(userId);

			return policies.Select(p => new UserPolicyResponseDTO
			{
				PolicyId = p.PolicyId,
				PolicyType = p.PolicyType.ToString(),
				Status = p.Status.ToString(),
				TotalPremium = p.PremiumAmount,
				PaidAmount = p.PaidAmount,
				RemainingAmount = p.PremiumAmount - p.PaidAmount,
				PremiumFrequency = p.PremiumFrequency.ToString(),
				StartDate = p.StartDate,
				EndDate = p.EndDate
			}).ToList();
		}
	





        // GET POLICY BY ID WITH FULL DETAILS
        public async Task<PolicyDetailDTO> GetPolicyByIdAsync(Guid policyId, Guid userId)
        {
            var policy = await _policyRepository.GetByIdWithDetailsAsync(policyId)
                ?? throw new KeyNotFoundException("Policy not found");

            if (policy.UserId != userId)
                throw new UnauthorizedAccessException("You are not authorized to view this policy");

            return new PolicyDetailDTO
            {
                PolicyId = policy.PolicyId,
                PolicyType = policy.PolicyType.ToString(),
                Status = policy.Status.ToString(),
                TotalPremium = policy.PremiumAmount,
                PaidAmount = policy.PaidAmount,
                RemainingAmount = policy.PremiumAmount - policy.PaidAmount,
                PremiumFrequency = policy.PremiumFrequency.ToString(),
                CreatedAt = policy.CreatedAt,
                StartDate = policy.StartDate,
                EndDate = policy.EndDate,
                CarDetails = policy.CarPolicy == null ? null : new CarDetailDTO
                {
                    CarModel = policy.CarPolicy.CarModel,
                    Color = policy.CarPolicy.Color,
                    VIN = policy.CarPolicy.VIN,
                    Year = policy.CarPolicy.Year
                },
                HomeDetails = policy.HomePolicy == null ? null : new HomeDetailDTO
                {
                    HouseCost = policy.HomePolicy.HouseCost,
                    Floors = policy.HomePolicy.Floors,
                    Address = policy.HomePolicy.Address
                },
                HealthDetails = policy.HealthPolicy == null ? null : new HealthDetailDTO
                {
                    Age = policy.HealthPolicy.Age,
                    HeightCm = policy.HealthPolicy.HeightCm,
                    WeightKg = policy.HealthPolicy.WeightKg,
                    IsSmoker = policy.HealthPolicy.IsSmoker,
                    HasChronicDisease = policy.HealthPolicy.HasChronicDisease,
                    CoverageAmount = policy.HealthPolicy.CoverageAmount
                }
            };
        }





        // GET PAYMENT HISTORY
        public async Task<List<PaymentHistoryDTO>> GetPaymentHistoryAsync(Guid policyId, Guid userId)
        {
            var policy = await _policyRepository.GetByIdAsync(policyId)
                ?? throw new KeyNotFoundException("Policy not found");

            if (policy.UserId != userId)
                throw new UnauthorizedAccessException("You are not authorized to view this policy");

            var payments = await _policyRepository.GetPaymentsByPolicyIdAsync(policyId);

            return payments.Select(p => new PaymentHistoryDTO
            {
                PaymentId = p.PaymentId,
                Amount = p.Amount,
                PaymentDate = p.PaymentDate,
                Status = p.Status,
                TransactionId = p.TransactionId
            }).ToList();
        }







        // CANCEL POLICY
        public async Task<string> CancelPolicyAsync(Guid policyId, Guid userId)
        {
            var policy = await _policyRepository.GetByIdAsync(policyId)
                ?? throw new KeyNotFoundException("Policy not found");

            // Guid.Empty means admin override — skip ownership check
            if (userId != Guid.Empty && policy.UserId != userId)
                throw new UnauthorizedAccessException("You are not authorized to cancel this policy");

            if (policy.Status == PolicyStatus.Cancelled)
                throw new InvalidOperationException("Policy is already cancelled");

            policy.Status = PolicyStatus.Cancelled;
            await _policyRepository.UpdateAsync(policy);
            await _policyRepository.SaveChangesAsync();

            return "Policy cancelled successfully";
        }







        // CREATE HOME POLICY
        public async Task<CreatePolicyResponseDTO> CreateHomePolicyAsync(CreateHomePolicyDTO dto, Guid userId)
        {
            var premiumResult = _premiumService.CalculateHomePremium(new HomePremiumDTO
            {
                HouseCost = dto.HouseCost,
                Floors = dto.Floors,
                HasFireSafety = dto.HasFireSafety,
                HasSecuritySystem = dto.HasSecuritySystem
            });

            var policyId = Guid.NewGuid();
            var policy = new Policy
            {
                PolicyId = policyId,
                UserId = userId,
                PolicyType = PolicyType.Home,
                PremiumAmount = premiumResult.AnnualPremium,
               
                PaidAmount = 0,
                PremiumFrequency = dto.PremiumFrequency,
                Status = PolicyStatus.Draft,
                CreatedAt = DateTime.UtcNow,
                HomePolicy = new HomePolicy
                {
                    HomePolicyId = Guid.NewGuid(),
                    PolicyId = policyId,
                    HouseCost = dto.HouseCost,
                    Floors = dto.Floors,
                    Address = dto.Address
                }
            };

            await _policyRepository.AddAsync(policy);
            await _policyRepository.SaveChangesAsync();

            return new CreatePolicyResponseDTO
            {
                PolicyId = policyId,
                Status = PolicyStatus.Draft.ToString(),
                AnnualPremium = premiumResult.AnnualPremium,
                Message = "Home policy created successfully. Proceed to payment."
            };
        }

        // ADMIN: GET ALL POLICIES WITH FILTERS
        public async Task<PagedResultDTO<AdminPolicyListDTO>> GetAllPoliciesAsync(AdminPolicyFilterDTO filter)
        {
            var (items, totalCount) = await _policyRepository.GetAllPoliciesFilteredAsync(
                filter.Status, filter.PolicyType, filter.UserId,
                filter.FromDate, filter.ToDate, filter.Page, filter.PageSize);

            return new PagedResultDTO<AdminPolicyListDTO>
            {
                Items = items.Select(p => new AdminPolicyListDTO
                {
                    PolicyId = p.PolicyId,
                    UserId = p.UserId,
                    PolicyType = p.PolicyType.ToString(),
                    Status = p.Status.ToString(),
                    TotalPremium = p.PremiumAmount,
                    PaidAmount = p.PaidAmount,
                    RemainingAmount = p.PremiumAmount - p.PaidAmount,
                    PremiumFrequency = p.PremiumFrequency.ToString(),
                    CreatedAt = p.CreatedAt,
                    StartDate = p.StartDate,
                    EndDate = p.EndDate
                }).ToList(),
                TotalCount = totalCount,
                Page = filter.Page,
                PageSize = filter.PageSize
            };
        }

        // ADMIN: GET POLICY STATS
        public async Task<PolicyStatsDTO> GetPolicyStatsAsync()
        {
            var policies =  await _policyRepository.GetPolicyStatsAsync();
			return new PolicyStatsDTO
			{
				TotalPolicies = policies.Count,
				ActivePolicies = policies.Count(p => p.Status == PolicyStatus.Active),
				DraftPolicies = policies.Count(p => p.Status == PolicyStatus.Draft),
				ExpiredPolicies = policies.Count(p => p.Status == PolicyStatus.Expired),
				CancelledPolicies = policies.Count(p => p.Status == PolicyStatus.Cancelled),
				TotalPremiumCollected = policies.Sum(p => p.PaidAmount),
				TotalOutstanding = policies.Sum(p => p.PremiumAmount - p.PaidAmount)
			};
		}
           
        // ADMIN: GET POLICY BY ID (no ownership check)
        public async Task<PolicyDetailDTO> AdminGetPolicyByIdAsync(Guid policyId)
        {
            var policy = await _policyRepository.GetByIdWithDetailsAsync(policyId)
                ?? throw new KeyNotFoundException("Policy not found");

            return new PolicyDetailDTO
            {
                PolicyId = policy.PolicyId,
                PolicyType = policy.PolicyType.ToString(),
                Status = policy.Status.ToString(),
                TotalPremium = policy.PremiumAmount,
                PaidAmount = policy.PaidAmount,
                RemainingAmount = policy.PremiumAmount - policy.PaidAmount,
                PremiumFrequency = policy.PremiumFrequency.ToString(),
                CreatedAt = policy.CreatedAt,
                StartDate = policy.StartDate,
                EndDate = policy.EndDate,
                CarDetails = policy.CarPolicy == null ? null : new CarDetailDTO
                {
                    CarModel = policy.CarPolicy.CarModel,
                    Color = policy.CarPolicy.Color,
                    VIN = policy.CarPolicy.VIN,
                    Year = policy.CarPolicy.Year
                },
                HomeDetails = policy.HomePolicy == null ? null : new HomeDetailDTO
                {
                    HouseCost = policy.HomePolicy.HouseCost,
                    Floors = policy.HomePolicy.Floors,
                    Address = policy.HomePolicy.Address
                },
                HealthDetails = policy.HealthPolicy == null ? null : new HealthDetailDTO
                {
                    Age = policy.HealthPolicy.Age,
                    HeightCm = policy.HealthPolicy.HeightCm,
                    WeightKg = policy.HealthPolicy.WeightKg,
                    IsSmoker = policy.HealthPolicy.IsSmoker,
                    HasChronicDisease = policy.HealthPolicy.HasChronicDisease,
                    CoverageAmount = policy.HealthPolicy.CoverageAmount
                }
            };
        }
    }
}
