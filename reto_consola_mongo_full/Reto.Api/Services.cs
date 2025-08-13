using BCrypt.Net;
using Reto.Api.Repositories;
using Reto.Shared.Models;

namespace Reto.Api.Services;

public interface ITokenService
{
    string CreateToken(User user);
}

public interface IAuthService
{
    Task<User> RegisterAsync(string email, string password);
    Task<string?> LoginAsync(string email, string password);
    Task<bool> UpdatePasswordAsync(string userId, string currentPassword, string newPassword);
}

public interface IProductService
{
    Task<List<Product>> GetAllAsync();
    Task<Product> CreateAsync(Product p);
    Task<bool> UpdateAsync(string id, string name, decimal price, int stock);
    Task<bool> DeleteAsync(string id);
}

public class TokenService : ITokenService
{
    private readonly string _key;
    private readonly string _issuer;
    private readonly string _audience;

    public TokenService(string key, string issuer, string audience)
    {
        _key = key; _issuer = issuer; _audience = audience;
    }

    public string CreateToken(User user)
    {
        var securityKey = new Microsoft.IdentityModel.Tokens.SymmetricSecurityKey(System.Text.Encoding.UTF8.GetBytes(_key));
        var credentials = new Microsoft.IdentityModel.Tokens.SigningCredentials(securityKey, Microsoft.IdentityModel.Tokens.SecurityAlgorithms.HmacSha256);

        var claims = new[]
        {
            new System.Security.Claims.Claim("sub", user.Id ?? ""),
            new System.Security.Claims.Claim("email", user.Email),
            new System.Security.Claims.Claim("role", user.Role),
        };

        var token = new System.IdentityModel.Tokens.Jwt.JwtSecurityToken(
            issuer: _issuer,
            audience: _audience,
            claims: claims,
            expires: DateTime.UtcNow.AddHours(2),
            signingCredentials: credentials);

        return new System.IdentityModel.Tokens.Jwt.JwtSecurityTokenHandler().WriteToken(token);
    }
}

public class AuthService : IAuthService
{
    private readonly IUserRepository _repo;
    private readonly ITokenService _tokens;

    public AuthService(IUserRepository repo, ITokenService tokens)
    {
        _repo = repo; _tokens = tokens;
    }

    public async Task<User> RegisterAsync(string email, string password)
    {
        var existing = await _repo.GetByEmailAsync(email);
        if (existing is not null) throw new InvalidOperationException("Email already registered");

        string salt = BCrypt.Net.BCrypt.GenerateSalt(12);
        string hash = BCrypt.Net.BCrypt.HashPassword(password, salt);

        var user = new User { Email = email, PasswordHash = hash, Role = "user", CreatedAt = DateTime.UtcNow };
        await _repo.CreateAsync(user);
        return user;
    }

    public async Task<string?> LoginAsync(string email, string password)
    {
        var user = await _repo.GetByEmailAsync(email);
        if (user is null) return null;
        bool ok = BCrypt.Net.BCrypt.Verify(password, user.PasswordHash);
        if (!ok) return null;
        return _tokens.CreateToken(user);
    }

    public async Task<bool> UpdatePasswordAsync(string userId, string currentPassword, string newPassword)
    {
        var user = await _repo.GetByIdAsync(userId);
        if (user is null) return false;
        if (!BCrypt.Net.BCrypt.Verify(currentPassword, user.PasswordHash)) return false;

        string newSalt = BCrypt.Net.BCrypt.GenerateSalt(12);
        string newHash = BCrypt.Net.BCrypt.HashPassword(newPassword, newSalt);
        return await _repo.UpdatePasswordAsync(userId, newHash);
    }
}

public class ProductService : IProductService
{
    private readonly IProductRepository _repo;
    public ProductService(IProductRepository repo) => _repo = repo;

    public Task<List<Product>> GetAllAsync() => _repo.GetAllAsync();
    public Task<Product> CreateAsync(Product p) => _repo.CreateAsync(p);
    public Task<bool> UpdateAsync(string id, string name, decimal price, int stock) => _repo.UpdateAsync(id, name, price, stock);
    public Task<bool> DeleteAsync(string id) => _repo.DeleteAsync(id);
}
