using System;
using AccountManagement.Shared.Events;

public class UserRegisteredEvent : BaseEvent
{
    public override string EventType => "user.registered";

    public int UserId { get; set; }
    public string OktaUserId { get; set; } = string.Empty;
    public string Email { get; set; } = string.Empty;
    public string Username { get; set; } = string.Empty;
    public string Role { get; set; } = "User";
}
