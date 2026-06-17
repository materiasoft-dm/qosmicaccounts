using System.Net.Http.Json;
using NUnit.Framework;

namespace QosmicAccounts.Tests;

[TestFixture]
public class AuthApiTests
{
    private readonly HttpClient _client = new();
    private const string BaseUrl = "http://localhost:5123";

    [Test]
    public async Task Login_WithValidCredentials_ReturnsToken()
    {
        var response = await _client.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new
        {
            email = "admin@qosmic.com",
            password = "Admin123!"
        });

        Assert.That(response.IsSuccessStatusCode, Is.True);

        var data = await response.Content.ReadFromJsonAsync<LoginResponse>();
        Assert.That(data, Is.Not.Null);
        Assert.That(data!.Token, Is.Not.Null.And.Not.Empty);
        Assert.That(data.User.Email, Is.EqualTo("admin@qosmic.com"));
        Assert.That(data.User.Role, Is.EqualTo("Admin"));
    }

    [Test]
    public async Task Login_WithInvalidCredentials_ReturnsUnauthorized()
    {
        var response = await _client.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new
        {
            email = "wrong@example.com",
            password = "WrongPassword!"
        });

        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Me_WithoutToken_ReturnsUnauthorized()
    {
        var response = await _client.GetAsync($"{BaseUrl}/api/auth/me");
        Assert.That(response.StatusCode, Is.EqualTo(System.Net.HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Me_WithValidToken_ReturnsUser()
    {
        // First login to get token
        var login = await _client.PostAsJsonAsync($"{BaseUrl}/api/auth/login", new
        {
            email = "admin@qosmic.com",
            password = "Admin123!"
        });
        var loginData = await login.Content.ReadFromJsonAsync<LoginResponse>();
        var token = loginData!.Token;

        // Set token header
        _client.DefaultRequestHeaders.Authorization =
            new System.Net.Http.Headers.AuthenticationHeaderValue("Bearer", token);

        var response = await _client.GetAsync($"{BaseUrl}/api/auth/me");
        Assert.That(response.IsSuccessStatusCode, Is.True);

        var userData = await response.Content.ReadFromJsonAsync<UserInfo>();
        Assert.That(userData, Is.Not.Null);
        Assert.That(userData!.Email, Is.EqualTo("admin@qosmic.com"));
    }
}

public record LoginResponse(string Token, UserInfo User);
public record UserInfo(string Id, string Email, string Name, string Role);