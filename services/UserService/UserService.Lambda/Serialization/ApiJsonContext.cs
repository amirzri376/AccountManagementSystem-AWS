using System.Text.Json.Serialization;
using AccountManagement.Shared.DTOs;
using AccountManagement.Shared.Events;
using UserService.Lambda.Models;

namespace UserService.Lambda.Serialization;

[JsonSourceGenerationOptions(WriteIndented = false, PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
[JsonSerializable(typeof(RegisterRequest))]
[JsonSerializable(typeof(RegisterResponse))]
[JsonSerializable(typeof(UserRegisteredEvent))]
[JsonSerializable(typeof(User))]
internal partial class ApiJsonContext : JsonSerializerContext
{
}