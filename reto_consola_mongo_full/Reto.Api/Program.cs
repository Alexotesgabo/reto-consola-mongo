using System.Text;
using FluentValidation;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.IdentityModel.Tokens;
using MongoDB.Driver;
using Reto.Shared.DTOs;
using Reto.Shared.Models;
using Reto.Api.Services;
using Reto.Api.Validation;
using Reto.Api.Repositories;

var builder = WebApplication.CreateBuilder(args);

var mongoConn = Environment.GetEnvironmentVariable("MONGO_CONNECTION") 
                ?? "mongodb://localhost:27017";
var jwtKey = Environment.GetEnvironmentVariable("JWT_KEY") 
             ?? "dev-key-change-me-please-1234567890123456";
var jwtIssuer = Environment.GetEnvironmentVariable("JWT_ISSUER") ?? "retolab";
var jwtAudience = Environment.GetEnvironmentVariable("JWT_AUDIENCE") ?? "retoclients";
var dbName = builder.Configuration["Mongo:Database"] ?? "retodb";

builder.Services.AddSingleton<IMongoClient>(_ => new MongoClient(mongoConn));
builder.Services.AddSingleton(sp => sp.GetRequiredService<IMongoClient>().GetDatabase(dbName));

builder.Services.AddSingleton<IUserRepository, UserRepository>();
builder.Services.AddSingleton<IProductRepository, ProductRepository>();
builder.Services.AddSingleton<ITokenService>(new TokenService(jwtKey, jwtIssuer, jwtAudience));
builder.Services.AddSingleton<IAuthService, AuthService>();
builder.Services.AddSingleton<IProductService, ProductService>();

builder.Services.AddValidatorsFromAssemblyContaining<RegisterRequestValidator>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidateAudience = true,
            ValidateIssuerSigningKey = true,
            ValidIssuer = jwtIssuer,
            ValidAudience = jwtAudience,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwtKey)),
            ClockSkew = TimeSpan.FromMinutes(2)
        };
    });

builder.Services.AddAuthorization();
builder.Services.AddCors(options =>
{
    var allowed = builder.Configuration.GetSection("AllowedOrigins").Get<string[]>() ?? Array.Empty<string>();
    options.AddPolicy("default", b => b.WithOrigins(allowed)
        .AllowAnyHeader()
        .AllowAnyMethod());
});

builder.Services.AddRateLimiter(options =>
{
    options.AddFixedWindowLimiter("authLimiter", o =>
    {
        o.Window = TimeSpan.FromSeconds(30);
        o.PermitLimit = 5;
        o.QueueLimit = 0;
    });
});

var app = builder.Build();

app.UseExceptionHandler(errorApp =>
{
    errorApp.Run(async context =>
    {
        context.Response.StatusCode = 500;
        await context.Response.WriteAsJsonAsync(new { error = "Internal server error" });
    });
});

app.UseHttpsRedirection();
app.UseCors("default");
app.UseRateLimiter();
app.UseAuthentication();
app.UseAuthorization();

app.MapPost("/auth/register", async (RegisterRequest req, IValidator<RegisterRequest> validator, IAuthService auth) =>
{
    var v = await validator.ValidateAsync(req);
    if (!v.IsValid) return Results.BadRequest(v.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));
    var user = await auth.RegisterAsync(req.Email.Trim(), req.Password);
    return Results.Ok(new UserResponse(user.Id!, user.Email, user.Role, user.CreatedAt));
}).RequireRateLimiting("authLimiter");

app.MapPost("/auth/login", async (LoginRequest req, IValidator<LoginRequest> validator, IAuthService auth) =>
{
    var v = await validator.ValidateAsync(req);
    if (!v.IsValid) return Results.BadRequest(v.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));
    var token = await auth.LoginAsync(req.Email.Trim(), req.Password);
    return token is null ? Results.Unauthorized() : Results.Ok(new { token });
}).RequireRateLimiting("authLimiter");

app.MapPut("/auth/password", async (UpdatePasswordRequest req, IValidator<UpdatePasswordRequest> validator, IAuthService auth, HttpContext http) =>
{
    var v = await validator.ValidateAsync(req);
    if (!v.IsValid) return Results.BadRequest(v.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));
    var userId = http.User.FindFirst("sub")?.Value;
    if (string.IsNullOrWhiteSpace(userId)) return Results.Unauthorized();
    var ok = await auth.UpdatePasswordAsync(userId, req.CurrentPassword, req.NewPassword);
    return ok ? Results.NoContent() : Results.BadRequest(new { error = "Invalid current password" });
}).RequireAuthorization();

app.MapGet("/products", async (IProductService svc) =>
    (await svc.GetAllAsync()).Select(p => new ProductDto(p.Id, p.Name, p.Price, p.Stock)))
   .RequireAuthorization();

app.MapPost("/products", async (ProductDto dto, IValidator<ProductDto> validator, IProductService svc) =>
{
    var v = await validator.ValidateAsync(dto);
    if (!v.IsValid) return Results.BadRequest(v.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));
    var created = await svc.CreateAsync(new Product { Name = dto.Name.Trim(), Price = dto.Price, Stock = dto.Stock });
    return Results.Created($"/products/{created.Id}", new ProductDto(created.Id, created.Name, created.Price, created.Stock));
}).RequireAuthorization();

app.MapPut("/products/{id}", async (string id, ProductDto dto, IValidator<ProductDto> validator, IProductService svc) =>
{
    var v = await validator.ValidateAsync(dto);
    if (!v.IsValid) return Results.BadRequest(v.Errors.Select(e => new { field = e.PropertyName, error = e.ErrorMessage }));
    var ok = await svc.UpdateAsync(id, dto.Name.Trim(), dto.Price, dto.Stock);
    return ok ? Results.NoContent() : Results.NotFound();
}).RequireAuthorization();

app.MapDelete("/products/{id}", async (string id, IProductService svc) =>
{
    var ok = await svc.DeleteAsync(id);
    return ok ? Results.NoContent() : Results.NotFound();
}).RequireAuthorization();

app.Run();
