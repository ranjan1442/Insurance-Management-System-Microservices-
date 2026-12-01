using ClaimService.Infrastructure.Persistance;
using ClaimService.Domain.IRepositories;
using ClaimService.Domain.Entities;
using ClaimService.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace ClaimService.Infrastructure.Repositories
{
	public class ClaimRepository : IClaimRepository
	{
		private readonly ClaimDbContext _context;

		public ClaimRepository(ClaimDbContext context)
		{
			_context = context;
		}

		public async Task AddClaimAsync(Claim claim)
		{
			if (claim == null) 
				throw new ArgumentNullException(nameof(claim), "Claim cannot be null");
			
			await _context.Claims.AddAsync(claim);
		}

		public async Task<Claim?> GetClaimByIdAsync(Guid claimId)
		{
			return await _context.Claims.FirstOrDefaultAsync(c => c.Id == claimId);
		}

		public async Task<List<Claim>> GetUserClaimsAsync(Guid userId, int page, int pageSize)
		{
			return await _context.Claims
				.Where(c => c.UserId == userId)
				.OrderByDescending(c => c.CreatedAt)
				.Skip((page - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync();
		}

		public async Task<int> GetUserClaimsCountAsync(Guid userId)
		{
			return await _context.Claims.CountAsync(c => c.UserId == userId);
		}

		public async Task UpdateClaimAsync(Claim claim)
		{
			_context.Claims.Update(claim);
		}

		public async Task<bool> HasActiveClaimForPolicyAsync(Guid policyId, Guid userId)
		{
			// A policy has an "active" claim if any claim for it is not Rejected or Closed
			return await _context.Claims.AnyAsync(c =>
				c.PolicyId == policyId &&
				c.UserId == userId &&
				c.Status != ClaimStatus.Rejected &&
				c.Status != ClaimStatus.Closed);
		}

		public async Task<Claim?> GetClaimWithDocumentsAsync(Guid claimId)
		{
			return await _context.Claims
				.Include(c => c.Documents)
				.FirstOrDefaultAsync(c => c.Id == claimId);
		}

		public async Task AddDocumentAsync(ClaimDocument document)
		{
			await _context.ClaimDocuments.AddAsync(document);
		}

		public async Task<List<ClaimDocument>> GetDocumentsByClaimIdAsync(Guid claimId)
		{
			return await _context.ClaimDocuments
				.Where(d => d.ClaimId == claimId)
				.OrderBy(d => d.UploadedAt)
				.ToListAsync();
		}

		public async Task<ClaimDocument?> GetDocumentByIdAsync(Guid documentId)
		{
			return await _context.ClaimDocuments.FirstOrDefaultAsync(d => d.Id == documentId);
		}

		public Task DeleteDocumentAsync(ClaimDocument document)
		{
			_context.ClaimDocuments.Remove(document);
			return Task.CompletedTask;
		}

		public async Task<(List<Claim> Items, int TotalCount)> GetAllClaimsFilteredAsync(
			string? status, Guid? userId, DateTime? fromDate, DateTime? toDate,
			int page, int pageSize)
		{
			var query = _context.Claims.AsQueryable();

			if (!string.IsNullOrWhiteSpace(status) &&
				Enum.TryParse<ClaimStatus>(status, true, out var parsedStatus))
				query = query.Where(c => c.Status == parsedStatus);

			if (userId.HasValue)
				query = query.Where(c => c.UserId == userId.Value);

			if (fromDate.HasValue)
				query = query.Where(c => c.CreatedAt >= fromDate.Value);

			if (toDate.HasValue)
				query = query.Where(c => c.CreatedAt <= toDate.Value);

			var totalCount = await query.CountAsync();

			var items = await query
				.OrderByDescending(c => c.SubmittedAt ?? c.CreatedAt)
				.Skip((page - 1) * pageSize)
				.Take(pageSize)
				.ToListAsync();

			return (items, totalCount);
		}

		public async Task SaveChangesAsync()
		{
			await _context.SaveChangesAsync();
		}

		public async Task<(int Total, int Draft, int Submitted, int UnderReview, int Approved, int Rejected, int Closed, decimal TotalAmount, decimal ApprovedAmount)> GetClaimStatsAsync()
		{
			var claims = await _context.Claims.ToListAsync();
			return (
				Total: claims.Count,
				Draft: claims.Count(c => c.Status == ClaimStatus.Draft),
				Submitted: claims.Count(c => c.Status == ClaimStatus.Submitted),
				UnderReview: claims.Count(c => c.Status == ClaimStatus.UnderReview),
				Approved: claims.Count(c => c.Status == ClaimStatus.Approved),
				Rejected: claims.Count(c => c.Status == ClaimStatus.Rejected),
				Closed: claims.Count(c => c.Status == ClaimStatus.Closed),
				TotalAmount: claims.Sum(c => c.ClaimAmount),
				ApprovedAmount: claims.Where(c => c.Status == ClaimStatus.Approved).Sum(c => c.ClaimAmount)
			);
		}
	}
}
