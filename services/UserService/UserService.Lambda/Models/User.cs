using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace UserService.Lambda.Models;

/// <summary>
/// User entity for UserService domain
/// Contains identity and profile information for OAuth2/OKTA integration
/// Authentication is handled by OKTA, this stores application-specific data
/// </summary>
[Table("Users")]
public class User
{
    [Key]
    public int Id { get; set; }
    
    // OAuth2/OKTA Integration
    [Required]
    [StringLength(100)]
    [Column(TypeName = "nvarchar(100)")]
    public string OktaUserId { get; set; } = string.Empty;  // Links to OKTA user
    
    [Required]
    [StringLength(100)]
    [Column(TypeName = "nvarchar(100)")]
    public string Username { get; set; } = string.Empty;
    
    [Required]
    [StringLength(150)]
    [Column(TypeName = "nvarchar(150)")]
    public string Email { get; set; } = string.Empty;
    
    // Profile Information (application-specific data)
    [StringLength(100)]
    public string? FirstName { get; set; }
    
    [StringLength(100)]
    public string? LastName { get; set; }
    
    [StringLength(500)]
    public string? ProfilePictureUrl { get; set; }
    
    // Admin Dashboard Tracking
    public bool IsActive { get; set; } = true;
    
    public DateTime? LastLoginAt { get; set; }
    
    // Audit Fields
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    public DateTime? UpdatedAt { get; set; }
    
    // Authorization (for YOUR application permissions)
    [Required]
    [StringLength(50)]
    public string Role { get; set; } = "User"; // User, Admin, SuperAdmin
}