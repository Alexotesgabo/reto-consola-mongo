using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using Reto.Shared.DTOs;

Console.WriteLine("Reto Console Client (API)"); 
Console.WriteLine("Base URL (default http://localhost:5000): ");
var baseUrl = Console.ReadLine();
if (string.IsNullOrWhiteSpace(baseUrl)) baseUrl = "http://localhost:5000";

var http = new HttpClient { BaseAddress = new Uri(baseUrl) };
string? token = null;

while (true)
{
    Console.WriteLine("\n1) Register  2) Login  3) List products  4) Add product  5) Update password  0) Exit");
    Console.Write("Choose: ");
    var key = Console.ReadLine();
    try
    {
        switch (key)
        {
            case "1": await Register(); break;
            case "2": await Login(); break;
            case "3": await ListProducts(); break;
            case "4": await AddProduct(); break;
            case "5": await UpdatePassword(); break;
            case "0": return;
        }
    }
    catch (Exception ex)
    {
        Console.WriteLine($"Error: {ex.Message}");
    }
}

async Task Register()
{
    Console.Write("Email: "); var email = Console.ReadLine() ?? "";
    Console.Write("Password: "); var pass = ReadPassword();
    var payload = JsonSerializer.Serialize(new RegisterRequest(email, pass));
    var res = await http.PostAsync("/auth/register", new StringContent(payload, Encoding.UTF8, "application/json"));
    var body = await res.Content.ReadAsStringAsync();
    Console.WriteLine($"Status: {res.StatusCode} {body}");
}

async Task Login()
{
    Console.Write("Email: "); var email = Console.ReadLine() ?? "";
    Console.Write("Password: "); var pass = ReadPassword();
    var payload = JsonSerializer.Serialize(new LoginRequest(email, pass));
    var res = await http.PostAsync("/auth/login", new StringContent(payload, Encoding.UTF8, "application/json"));
    var body = await res.Content.ReadAsStringAsync();
    if (res.IsSuccessStatusCode)
    {
        var doc = JsonDocument.Parse(body);
        token = doc.RootElement.GetProperty("token").GetString();
        http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        Console.WriteLine("Logged in.");
    }
    else
    {
        Console.WriteLine($"Login failed: {body}");
    }
}

async Task ListProducts()
{
    RequireAuth();
    var res = await http.GetAsync("/products");
    Console.WriteLine(await res.Content.ReadAsStringAsync());
}

async Task AddProduct()
{
    RequireAuth();
    Console.Write("Name: "); var name = Console.ReadLine() ?? "";
    Console.Write("Price: "); var price = decimal.Parse(Console.ReadLine() ?? "0");
    Console.Write("Stock: "); var stock = int.Parse(Console.ReadLine() ?? "0");
    var payload = JsonSerializer.Serialize(new ProductDto(null, name, price, stock));
    var res = await http.PostAsync("/products", new StringContent(payload, Encoding.UTF8, "application/json"));
    Console.WriteLine(await res.Content.ReadAsStringAsync());
}

async Task UpdatePassword()
{
    RequireAuth();
    Console.Write("Current password: "); var cur = ReadPassword();
    Console.Write("New password: "); var nw = ReadPassword();
    var payload = JsonSerializer.Serialize(new UpdatePasswordRequest(cur, nw));
    var res = await http.PutAsync("/auth/password", new StringContent(payload, Encoding.UTF8, "application/json"));
    Console.WriteLine($"Status: {res.StatusCode}");
}

void RequireAuth()
{
    if (string.IsNullOrEmpty(token)) throw new InvalidOperationException("Please login first.");
}

string ReadPassword()
{
    var sb = new StringBuilder();
    while (true)
    {
        var key = Console.ReadKey(true);
        if (key.Key == ConsoleKey.Enter) break;
        if (key.Key == ConsoleKey.Backspace)
        {
            if (sb.Length > 0) { sb.Length--; Console.Write("\b \b"); }
        }
        else
        {
            sb.Append(key.KeyChar);
            Console.Write("*"); 
        }
    }
    Console.WriteLine();
    return sb.ToString();
}
