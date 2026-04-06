using Microsoft.EntityFrameworkCore;
using ClaimService.Domain.Entities;

namespace ClaimService.Infrastructure.Persistance
{
	public class ClaimDbContext : DbContext
	{
		public ClaimDbContext(DbContextOptions<ClaimDbContext> options)
			: base(options) { }

		public DbSet<Claim> Claims { get; set; }
		public DbSet<ClaimDocument> ClaimDocuments { get; set; }

		protected override void OnModelCreating(ModelBuilder modelBuilder)
		{
			base.OnModelCreating(modelBuilder);

			modelBuilder.Entity<Claim>(entity =>
			{
				entity.HasKey(c => c.Id);
				entity.Property(c => c.Status).HasConversion<string>();
				entity.Property(c => c.ClaimAmount).HasPrecision(18, 2);

				// One Claim → Many Documents
				entity.HasMany(c => c.Documents)
					  .WithOne(d => d.Claim)
					  .HasForeignKey(d => d.ClaimId)
					  .OnDelete(DeleteBehavior.Cascade);
			});

			modelBuilder.Entity<ClaimDocument>(entity =>
			{
				entity.HasKey(d => d.Id);
			});
		}
	}
}
