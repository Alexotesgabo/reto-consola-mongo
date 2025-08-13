using MongoDB.Driver;
using Reto.Shared.Models;

namespace Reto.Api.Repositories;

public interface IUserRepository
{
    Task<User?> GetByEmailAsync(string email);
    Task<User?> GetByIdAsync(string id);
    Task CreateAsync(User user);
    Task<bool> UpdatePasswordAsync(string id, string newPasswordHash);
}

public interface IProductRepository
{
    Task<List<Product>> GetAllAsync();
    Task<Product> CreateAsync(Product product);
    Task<bool> UpdateAsync(string id, string name, decimal price, int stock);
    Task<bool> DeleteAsync(string id);
}

public class UserRepository : IUserRepository
{
    private readonly IMongoCollection<User> _users;

    public UserRepository(IMongoDatabase db)
    {
        _users = db.GetCollection<User>("users");
        var emailIndex = new CreateIndexModel<User>(Builders<User>.IndexKeys.Ascending(u => u.Email),
            new CreateIndexOptions { Unique = true });
        _users.Indexes.CreateOne(emailIndex);
    }

    public async Task<User?> GetByEmailAsync(string email)
        => await _users.Find(u => u.Email == email).FirstOrDefaultAsync();

    public async Task<User?> GetByIdAsync(string id)
        => await _users.Find(u => u.Id == id).FirstOrDefaultAsync();

    public Task CreateAsync(User user) => _users.InsertOneAsync(user);

    public async Task<bool> UpdatePasswordAsync(string id, string newPasswordHash)
    {
        var update = Builders<User>.Update.Set(u => u.PasswordHash, newPasswordHash);
        var result = await _users.UpdateOneAsync(u => u.Id == id, update);
        return result.ModifiedCount == 1;
    }
}

public class ProductRepository : IProductRepository
{
    private readonly IMongoCollection<Product> _products;

    public ProductRepository(IMongoDatabase db)
    {
        _products = db.GetCollection<Product>("products");
        var nameIndex = new CreateIndexModel<Product>(Builders<Product>.IndexKeys.Ascending(p => p.Name),
            new CreateIndexOptions { Unique = true });
        _products.Indexes.CreateOne(nameIndex);
    }

    public async Task<List<Product>> GetAllAsync()
        => await _products.Find(_ => true).ToListAsync();

    public async Task<Product> CreateAsync(Product product)
    {
        await _products.InsertOneAsync(product);
        return product;
    }

    public async Task<bool> UpdateAsync(string id, string name, decimal price, int stock)
    {
        var update = Builders<Product>.Update
            .Set(p => p.Name, name)
            .Set(p => p.Price, price)
            .Set(p => p.Stock, stock);
        var result = await _products.UpdateOneAsync(p => p.Id == id, update);
        return result.ModifiedCount == 1;
    }

    public async Task<bool> DeleteAsync(string id)
    {
        var result = await _products.DeleteOneAsync(p => p.Id == id);
        return result.DeletedCount == 1;
    }
}
