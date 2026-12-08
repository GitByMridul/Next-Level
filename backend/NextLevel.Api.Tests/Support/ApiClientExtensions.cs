using System.Net.Http.Headers;
using System.Net.Http.Json;
using NextLevel.Api.Dtos.Auth;

namespace NextLevel.Api.Tests.Support;

public static class ApiClientExtensions
{
    /// <summary>Registers a fresh player and returns an HttpClient that sends their token.</summary>
    public static async Task<HttpClient> CreateAuthenticatedClientAsync(this NextLevelApiFactory factory, string? email = null)
    {
        var client = factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/register", new RegisterRequest
        {
            Email = email ?? $"player-{Guid.NewGuid():N}@example.com",
            Password = "Password123!",
            DisplayName = "Tester",
        });
        response.EnsureSuccessStatusCode();

        var auth = await response.Content.ReadFromJsonAsync<AuthResponse>(JsonDefaults.Options);
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth!.Token);
        return client;
    }
}
