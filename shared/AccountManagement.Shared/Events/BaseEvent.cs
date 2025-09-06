namespace AccountManagement.Shared.Events;

/// <summary>
/// Base class for all domain events in the system
/// Provides common properties for event sourcing and auditing
/// </summary>
public abstract class BaseEvent
{
    /// <summary>
    /// Unique identifier for this event instance
    /// </summary>
    public Guid EventId { get; set; } = Guid.NewGuid();
    
    /// <summary>
    /// When this event occurred (UTC)
    /// </summary>
    public DateTime Timestamp { get; set; } = DateTime.UtcNow;
    
    /// <summary>
    /// Version of the event schema (for future compatibility)
    /// </summary>
    public int Version { get; set; } = 1;
    
    /// <summary>
    /// Which service published this event
    /// </summary>
    public string Source { get; set; } = string.Empty;
    
    /// <summary>
    /// Type of event for routing and filtering
    /// </summary>
    public abstract string EventType { get; }
}