using Microsoft.EntityFrameworkCore;
using AuthService.Lambda.Models;

namespace AuthService.Lambda.Data;

/// <summary>
/// Database context for AuthService
/// This connects all our models and defines their relationships
/// </summary>
public class AuthDbContext : DbContext
{
    public AuthDbContext(DbContextOptions<AuthDbContext> options) : base(options)
    {
    }

    /// <summary>
    /// Authenticated users table
    /// </summary>
    public DbSet<AuthUser> AuthUsers { get; set; } = null!;


    /// <summary>
    /// User permissions table
    /// </summary>
    public DbSet<UserPermission> UserPermissions { get; set; } = null!;

    /// <summary>
    /// Audit logs table
    /// </summary>
    public DbSet<AuditLog> AuditLogs { get; set; } = null!;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        // Configure AuthUser entity
        modelBuilder.Entity<AuthUser>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.Email).IsUnique();
            entity.HasIndex(e => e.Username).IsUnique();
            
            entity.Property(e => e.CreatedAt).HasDefaultValueSql("GETUTCDATE()");
            entity.Property(e => e.UpdatedAt).HasDefaultValueSql("GETUTCDATE()");
        });


        // Configure UserPermission entity
        modelBuilder.Entity<UserPermission>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => new { e.AuthUserId, e.PermissionName }).IsUnique();
            entity.HasIndex(e => e.Resource);
            entity.HasIndex(e => e.Action);
            
            entity.Property(e => e.GrantedAt).HasDefaultValueSql("GETUTCDATE()");

            // Foreign key relationship
            entity.HasOne(e => e.AuthUser)
                  .WithMany()
                  .HasForeignKey(e => e.AuthUserId)
                  .OnDelete(DeleteBehavior.Cascade);
        });

        // Configure AuditLog entity
        modelBuilder.Entity<AuditLog>(entity =>
        {
            entity.HasKey(e => e.Id);
            entity.HasIndex(e => e.EventType);
            entity.HasIndex(e => e.Timestamp);
            entity.HasIndex(e => e.AuthUserId);
            entity.HasIndex(e => e.IsSuccess);
            
            entity.Property(e => e.Timestamp).HasDefaultValueSql("GETUTCDATE()");

            // Foreign key relationship (nullable)
            entity.HasOne(e => e.AuthUser)
                  .WithMany()
                  .HasForeignKey(e => e.AuthUserId)
                  .OnDelete(DeleteBehavior.SetNull);
        });
    }
}
