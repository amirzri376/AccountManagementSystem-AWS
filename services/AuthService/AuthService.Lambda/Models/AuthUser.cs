using System.ComponentModel.DataAnnotations;

namespace AuthService.Lambda.Models;

/// <summary>
/// Represents an authenticated user in the AuthService database
/// This stores authentication data and basic user information
/// </summary>
public class AuthUser
{
    [Key]
    public int Id { get; set; }
    
    /// <summary>
    /// User's email for authentication
    /// </summary>
    [Required]
    [MaxLength(255)]
    public string Email { get; set; } = string.Empty;
    
    /// <summary>
    /// Hashed password for local authentication
    /// </summary>
    [Required]
    [MaxLength(255)]
    public string PasswordHash { get; set; } = string.Empty;
    
    /// <summary>
    /// User's username
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string Username { get; set; } = string.Empty;
    
    /// <summary>
    /// User's first name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string FirstName { get; set; } = string.Empty;
    
    /// <summary>
    /// User's last name
    /// </summary>
    [Required]
    [MaxLength(100)]
    public string LastName { get; set; } = string.Empty;
    
    /// <summary>
    /// User's role for authorization (User, Admin, SuperAdmin)
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string Role { get; set; } = "User";
    
    /// <summary>
    /// When this auth record was created
    /// </summary>
    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// When this auth record was last updated
    /// </summary>
    public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Whether this user is active for authentication
    /// </summary>
    public bool IsActive { get; set; } = true;
}
