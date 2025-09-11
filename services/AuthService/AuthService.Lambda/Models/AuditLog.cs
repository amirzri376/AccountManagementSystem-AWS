using System.ComponentModel.DataAnnotations;

namespace AuthService.Lambda.Models;

/// <summary>
/// Represents audit logs for authentication events
/// This records all security events for monitoring and compliance
/// </summary>
public class AuditLog
{
    [Key]
    public int Id { get; set; }
    
    /// <summary>
    /// Reference to the AuthUser (nullable for failed login attempts)
    /// This links the event to a specific user, if available
    /// </summary>
    public int? AuthUserId { get; set; }
    
    /// <summary>
    /// Event type (e.g., "login", "logout", "token_refresh", "permission_denied")
    /// This categorizes what happened
    /// </summary>
    [Required]
    [MaxLength(50)]
    public string EventType { get; set; } = string.Empty;
    
    /// <summary>
    /// Event description
    /// This provides details about what happened
    /// </summary>
    [MaxLength(500)]
    public string? Description { get; set; }
    
    /// <summary>
    /// IP address of the client
    /// This helps track where the event came from
    /// </summary>
    [MaxLength(45)] // IPv6 max length
    public string? IpAddress { get; set; }
    
    /// <summary>
    /// User agent string (browser/device info)
    /// This helps identify the client device
    /// </summary>
    [MaxLength(500)]
    public string? UserAgent { get; set; }
    
    /// <summary>
    /// Whether the event was successful
    /// This helps identify failed attempts vs successful actions
    /// </summary>
    public bool IsSuccess { get; set; }
    
    /// <summary>
    /// Error message if the event failed
    /// This provides details about what went wrong
    /// </summary>
    [MaxLength(1000)]
    public string? ErrorMessage { get; set; }
    
    /// <summary>
    /// When the event occurred
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Additional metadata as JSON
    /// This can store extra information about the event
    /// </summary>
    [MaxLength(2000)]
    public string? Metadata { get; set; }
    
    /// <summary>
    /// Navigation property to AuthUser
    /// This allows accessing the user from the audit log
    /// </summary>
    public virtual AuthUser? AuthUser { get; set; }
}
