using Microsoft.EntityFrameworkCore;
using UserService.Lambda.Models;

namespace UserService.Lambda.Data;

/// <summary>
/// Database context for UserService - follows Database Per Service pattern
/// Each microservice owns its data completely
/// </summary>
public class UserDbContext : DbContext
{
    public UserDbContext(DbContextOptions<UserDbContext> options) : base(options)
    {
    }

    public DbSet<User> Users { get; set; }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        
        // User entity configuration - only what's needed beyond data annotations
        modelBuilder.Entity<User>(entity =>
        {
            // Unique constraints for business rules (prevents duplicate users/emails)
            entity.HasIndex(e => e.Username).IsUnique();
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.AuthUserId).IsUnique(); // Each AuthService user maps to one UserService user
            
            // Database-level default values
            entity.Property(e => e.CreatedAt)
                .HasDefaultValueSql("GETUTCDATE()")
                .ValueGeneratedOnAdd();
                
            entity.Property(e => e.Role)
                .HasDefaultValue("User");
        });
    }
}