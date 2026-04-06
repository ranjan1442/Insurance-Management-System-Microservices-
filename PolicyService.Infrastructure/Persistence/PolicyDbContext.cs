using Microsoft.EntityFrameworkCore;
using PolicyService.Domain.Entities;

namespace PolicyService.Infrastructure.Persistence
{
    public class PolicyDbContext : DbContext
    {
        public PolicyDbContext(DbContextOptions<PolicyDbContext> options) : base(options) { }

        public DbSet<Policy> Policies { get; set; } = null!;
        public DbSet<CarPolicy> CarPolicies { get; set; } = null!;
        public DbSet<HomePolicy> HomePolicies { get; set; } = null!;
        public DbSet<HealthPolicy> HealthPolicies { get; set; } = null!;
        public DbSet<Payment> Payments { get; set; } = null!;

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            base.OnModelCreating(modelBuilder);

            modelBuilder.Entity<Policy>(entity =>
            {
                entity.HasKey(p => p.PolicyId);
                entity.Property(p => p.PolicyType).HasConversion<string>();
                entity.Property(p => p.PremiumFrequency).HasConversion<string>();
                entity.Property(p => p.Status).HasConversion<string>();

                // One-to-One: Policy → CarPolicy
                entity.HasOne(p => p.CarPolicy)
                      .WithOne(c => c.Policy)
                      .HasForeignKey<CarPolicy>(c => c.PolicyId);

                // One-to-One: Policy → HomePolicy
                entity.HasOne(p => p.HomePolicy)
                      .WithOne(h => h.Policy)
                      .HasForeignKey<HomePolicy>(h => h.PolicyId);

                // One-to-One: Policy → HealthPolicy
                entity.HasOne(p => p.HealthPolicy)
                      .WithOne(h => h.Policy)
                      .HasForeignKey<HealthPolicy>(h => h.PolicyId);

                // One-to-Many: Policy → Payments
                entity.HasMany(p => p.Payments)
                      .WithOne(pay => pay.Policy)
                      .HasForeignKey(pay => pay.PolicyId)
                      .OnDelete(DeleteBehavior.Cascade);
            });

            modelBuilder.Entity<CarPolicy>(entity =>
            {
                entity.HasKey(c => c.CarPolicyId);
                entity.HasIndex(c => c.PolicyId).IsUnique();
            });

            modelBuilder.Entity<HomePolicy>(entity =>
            {
                entity.HasKey(h => h.HomePolicyId);
                entity.HasIndex(h => h.PolicyId).IsUnique();
            });

            modelBuilder.Entity<HealthPolicy>(entity =>
            {
                entity.HasKey(h => h.HealthPolicyId);
                entity.HasIndex(h => h.PolicyId).IsUnique();
            });

            modelBuilder.Entity<Payment>(entity =>
            {
                entity.HasKey(p => p.PaymentId);
            });
        }
    }
}
