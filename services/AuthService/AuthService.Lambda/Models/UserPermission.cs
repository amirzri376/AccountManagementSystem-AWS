using System.ComponentModel.DataAnnotations;

namespace AuthService.Lambda.Models;

/// <summary>
/// Represents user permissions for authorization
/// This stores what each user is allowed to do based on their role
/// </summary>
public class UserPermission
{
    [Key]
    public int Id { get; set; }
    
    /// <summary>
    /// Reference to the AuthUser
    /// This links the permission to a specific user
    /// </summary>
    public int AuthUserId { get; set; }
    
    /// <summary>
    /// Permission name (e.g., "read:users", "write:orders")
    /// This describes what the user can do
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string PermissionName { get; set; } = string.Empty;
    
    /// <summary>
    /// Resource the permission applies to (e.g., "users", "orders")
    /// This is what the user can access
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Resource { get; set; } = string.Empty;
    
    /// <summary>
    /// Action allowed (e.g., "read", "write", "delete")
    /// This is what the user can do to the resource
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Action { get; set; } = string.Empty;
    
    /// <summary>
    /// When this permission was granted
    /// </summary>
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// When this permission expires (null = never expires)
    /// </summary>
    public DateTime? ExpiresAt { get; set; }
    
    /// <summary>
    /// Whether this permission is active
    /// </summary>
    public bool IsActive { get; set; } = true;
    
    /// <summary>
    /// Navigation property to AuthUser
    /// This allows accessing the user from the permission
    /// </summary>
    public virtual AuthUser AuthUser { get; set; } = null!;
}
