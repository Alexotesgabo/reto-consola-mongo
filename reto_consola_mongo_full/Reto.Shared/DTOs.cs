namespace Reto.Shared.DTOs;

public record RegisterRequest(string Email, string Password);
public record LoginRequest(string Email, string Password);
public record UpdatePasswordRequest(string CurrentPassword, string NewPassword);

public record UserResponse(string Id, string Email, string Role, DateTime CreatedAt);
public record ProductDto(string? Id, string Name, decimal Price, int Stock);
