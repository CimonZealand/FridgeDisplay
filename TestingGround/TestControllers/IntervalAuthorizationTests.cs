using System.IdentityModel.Tokens.Jwt;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text.Json;
using FridgeDisplay.Controllers;
using FridgeDisplay.Models;
using FridgeDisplay.Repositories;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using Microsoft.IdentityModel.Tokens;
using Xunit;

namespace TestingGround.TestControllers;

public class IntervalAuthorizationTests
{
    private static readonly Interval NewLimits = new()
    {
        MinTemperature = 2,
        MaxTemperature = 6,
        MinHumidity = 55,
        MaxHumidity = 75
    };

    [Fact]
    public async Task TestPutMethod_WithoutToken_Returns401AndKeepsLimits()
    {
        // Arrange
        using var api = new TestApi();
        using var client = api.CreateHttpsClient();
        var before = await GetLimits(client);

        // Act
        using var response = await PutLimits(client, NewLimits);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertLimits(before, await GetLimits(client));
    }

    [Fact]
    public async Task TestPutMethod_WithExpiredAdminToken_Returns401AndKeepsLimits()
    {
        // Arrange
        using var api = new TestApi();
        using var client = api.CreateHttpsClient();
        var before = await GetLimits(client);
        var token = api.CreateTestAdminAudienceToken(role: "Admin", expired: true);

        // Act
        using var response = await PutLimits(client, NewLimits, token);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertLimits(before, await GetLimits(client));
    }

    [Fact]
    public async Task TestPutMethod_WithoutAdminRole_Returns403AndKeepsLimits()
    {
        // Arrange
        using var api = new TestApi();
        using var client = api.CreateHttpsClient();
        var before = await GetLimits(client);
        var token = api.CreateTestAdminAudienceToken();

        // Act
        using var response = await PutLimits(client, NewLimits, token);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        AssertLimits(before, await GetLimits(client));
    }

    [Fact]
    public async Task TestPutMethod_WithPiToken_Returns401AndKeepsLimits()
    {
        // Arrange
        using var api = new TestApi();
        using var client = api.CreateHttpsClient();
        var before = await GetLimits(client);
        var token = await api.GetPiToken(client);

        // Act
        using var response = await PutLimits(client, NewLimits, token);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertLimits(before, await GetLimits(client));
    }

    [Fact]
    public async Task TestPutMethod_WithTokenFromAdminLogin_Returns200AndSavesLimits()
    {
        // Arrange
        using var api = new TestApi();
        using var client = api.CreateHttpsClient();
        var token = await LogInAsAdmin(client);

        // Act
        using var response = await PutLimits(client, NewLimits, token);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertLimits(NewLimits, await GetLimits(client));
    }

    [Fact]
    public async Task TestPutMethod_WithAdminAndReversedTemperatureBounds_Returns400AndKeepsLimits()
    {
        // Arrange
        using var api = new TestApi();
        using var client = api.CreateHttpsClient();
        var before = await GetLimits(client);
        var token = await LogInAsAdmin(client);
        var invalidLimits = new Interval { MinTemperature = 8, MaxTemperature = 4 };

        // Act
        using var response = await PutLimits(client, invalidLimits, token);

        // Assert
        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        AssertLimits(before, await GetLimits(client));
    }

    [Fact]
    public async Task TestResetMethod_WithoutToken_Returns401AndKeepsLimits()
    {
        // Arrange
        using var api = new TestApi();
        api.Intervals.UpdateInterval(NewLimits);
        using var client = api.CreateHttpsClient();

        // Act
        using var response = await ResetLimits(client);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        AssertLimits(NewLimits, await GetLimits(client));
    }

    [Fact]
    public async Task TestResetMethod_WithoutAdminRole_Returns403AndKeepsLimits()
    {
        // Arrange
        using var api = new TestApi();
        api.Intervals.UpdateInterval(NewLimits);
        using var client = api.CreateHttpsClient();
        var token = api.CreateTestAdminAudienceToken();

        // Act
        using var response = await ResetLimits(client, token);

        // Assert
        Assert.Equal(HttpStatusCode.Forbidden, response.StatusCode);
        AssertLimits(NewLimits, await GetLimits(client));
    }

    [Fact]
    public async Task TestResetMethod_WithAdminToken_Returns200AndRestoresDefaults()
    {
        // Arrange
        using var api = new TestApi();
        api.Intervals.UpdateInterval(NewLimits);
        using var client = api.CreateHttpsClient();
        var token = await LogInAsAdmin(client);

        // Act
        using var response = await ResetLimits(client, token);

        // Assert
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        AssertLimits(new Interval(), await GetLimits(client));
    }

    [Fact]
    public async Task TestLoginMethod_WithWrongPassword_Returns401()
    {
        // Arrange
        using var api = new TestApi();
        using var client = api.CreateHttpsClient();
        var credentials = new { userName = "admin", password = "ForkertTestKode123!" };

        // Act
        using var response = await client.PostAsJsonAsync("/api/login/login", credentials);

        // Assert
        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    private static async Task<HttpResponseMessage> PutLimits(
        HttpClient client, Interval limits, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Put, "/api/interval")
        {
            Content = JsonContent.Create(limits)
        };

        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    private static async Task<HttpResponseMessage> ResetLimits(HttpClient client, string? token = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/interval/reset");
        if (token is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        }

        return await client.SendAsync(request);
    }

    private static async Task<string> LogInAsAdmin(HttpClient client)
    {
        using var response = await client.PostAsJsonAsync("/api/login/login", new
        {
            userName = "admin",
            password = TestApi.TestPassword
        });
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        return await ReadAccessToken(response);
    }

    private static async Task<string> ReadAccessToken(HttpResponseMessage response)
    {
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        var token = body.GetProperty("access_token").GetString();
        Assert.False(string.IsNullOrWhiteSpace(token));
        return token!;
    }

    private static async Task<Interval> GetLimits(HttpClient client)
    {
        return await client.GetFromJsonAsync<Interval>("/api/interval")
            ?? throw new InvalidOperationException("GET /api/interval returnerede ingen grænser.");
    }

    private static void AssertLimits(Interval expected, Interval actual)
    {
        Assert.Equal(expected.MinTemperature, actual.MinTemperature);
        Assert.Equal(expected.MaxTemperature, actual.MaxTemperature);
        Assert.Equal(expected.MinHumidity, actual.MinHumidity);
        Assert.Equal(expected.MaxHumidity, actual.MaxHumidity);
    }

    private sealed class TestApi : WebApplicationFactory<IntervalController>
    {
        public const string TestPassword = "OnlyForIntegrationTests123!";
        private readonly byte[] _adminKey = RandomNumberGenerator.GetBytes(32);
        private readonly string _piSecret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32));

        public IntervalRepoList Intervals { get; } = new();

        public HttpClient CreateHttpsClient()
        {
            return CreateClient(new WebApplicationFactoryClientOptions
            {
                BaseAddress = new Uri("https://localhost")
            });
        }

        protected override IHost CreateHost(IHostBuilder builder)
        {
            builder.ConfigureHostConfiguration(config =>
                config.AddInMemoryCollection(new Dictionary<string, string?>
                {
                    ["DeviceJwt:SigningKey"] = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)),
                    ["DeviceJwt:PiSecret"] = _piSecret,
                    ["AdminJwt:SigningKey"] = Convert.ToBase64String(_adminKey),
                    ["AdminPassword"] = TestPassword,
                    ["Measurements:UseTestData"] = "true"
                }));

            return base.CreateHost(builder);
        }

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<IIntervalRepo>();
                services.AddSingleton<IIntervalRepo>(Intervals);
                services.RemoveAll<IAdminRepo>();
                services.AddSingleton<IAdminRepo>(new AdminRepoList());
            });
        }

        public async Task<string> GetPiToken(HttpClient client)
        {
            using var request = new HttpRequestMessage(HttpMethod.Post, "/api/device-token");
            request.Headers.Add("X-Device-Secret", _piSecret);

            using var response = await client.SendAsync(request);
            Assert.Equal(HttpStatusCode.OK, response.StatusCode);
            return await ReadAccessToken(response);
        }

        public string CreateTestAdminAudienceToken(string? role = null, bool expired = false)
        {
            var now = DateTime.UtcNow;
            var claims = new List<Claim> { new("sub", "staff-test") };

            if (role is not null)
            {
                claims.Add(new Claim("role", role));
            }

            var token = new JwtSecurityToken(
                issuer: "FridgeDisplay",
                audience: "FridgeDisplay.Admin",
                claims: claims,
                notBefore: now.AddHours(-1),
                expires: expired ? now.AddMinutes(-30) : now.AddMinutes(5),
                signingCredentials: new SigningCredentials(
                    new SymmetricSecurityKey(_adminKey), SecurityAlgorithms.HmacSha256));

            return new JwtSecurityTokenHandler().WriteToken(token);
        }
    }
}

