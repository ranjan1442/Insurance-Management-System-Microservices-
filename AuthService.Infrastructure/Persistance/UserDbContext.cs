using AuthService.Domain.Entities;
using AuthService.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace AuthService.Infrastructure.Persistance
{
    public class UserDbContext : IdentityDbContext<ApplicationUser, ApplicationRole, Guid>
    {
        public UserDbContext(DbContextOptions<UserDbContext> options) : base(options)
        {
        }

		public DbSet<RefreshToken> RefreshTokens { get; set; } = null!;
		public DbSet<EmailConfirmationOtp> EmailConfirmationOtps { get; set; } = null!;
		public DbSet<PasswordResetOtp> PasswordResetOtps { get; set; } = null!;

		public DbSet<Table1> Table1{ get; set; }
		protected override void OnModelCreating(ModelBuilder builder)
		{ 
			base.OnModelCreating(builder);
			builder.Entity<RefreshToken>(entity =>
			{
				// Configure foreign key explicitly, ensure EF uses the existing UserId column:
				entity.HasOne<ApplicationUser>() // Navigation to ApplicationUser
				.WithMany(u => u.RefreshTokens) // Collection navigation on ApplicationUser
				.HasForeignKey(rt => rt.UserId) // Explicit FK property
				.IsRequired()
				.OnDelete(DeleteBehavior.Cascade);
			});

			// Rename Identity tables here:
			builder.Entity<ApplicationUser>().ToTable("Users");
			builder.Entity<ApplicationRole>().ToTable("Roles");
			builder.Entity<IdentityUserRole<Guid>>().ToTable("UserRoles");
			builder.Entity<IdentityUserClaim<Guid>>().ToTable("UserClaims");
			builder.Entity<IdentityUserLogin<Guid>>().ToTable("UserLogins");
			builder.Entity<IdentityRoleClaim<Guid>>().ToTable("RoleClaims");
			builder.Entity<IdentityUserToken<Guid>>().ToTable("UserTokens");

			var adminRoleId = Guid.Parse("c4a3298c-6198-4d12-bd1a-56d1d1ce0aa7");
			var customerRoleId = Guid.Parse("38b657f4-ac20-4a5c-b2a3-16dfad61c381");

			builder.Entity<ApplicationRole>().HasData(
			new ApplicationRole
			{
				Id = adminRoleId,
				Name = "Admin",
				NormalizedName = "ADMIN",
				Description = "Administrator with full permissions",
				ConcurrencyStamp = "a1b2c3d4-0000-0000-0000-000000000001"
			},
			new ApplicationRole
			{
				Id = customerRoleId,
				Name = "Customer",
				NormalizedName = "CUSTOMER",
				Description = "Customer with Loan application permissions",
				ConcurrencyStamp = "a1b2c3d4-0000-0000-0000-000000000002"
			}
			);
		}
    }
}
