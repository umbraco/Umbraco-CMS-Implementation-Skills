using System.Text.Json;

namespace Acme.PartnerSync;

public sealed class UmbracoTokenCache(IHttpClientFactory httpClientFactory, IConfiguration configuration)
{
    private string? _token;
    private DateTime _expires = DateTime.MinValue;

    public async Task<string> GetTokenAsync(CancellationToken cancellationToken)
    {
        if (_token is not null && DateTime.UtcNow < _expires)
        {
            return _token;
        }

        HttpClient client = httpClientFactory.CreateClient();
        HttpResponseMessage response = await client.PostAsync(
            $"{configuration["Umbraco:BaseUrl"]}/umbraco/delivery/api/v1/security/member/token",
            new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = configuration["Umbraco:ClientId"]!,
                ["client_secret"] = configuration["Umbraco:ClientSecret"]!,
            }),
            cancellationToken);
        response.EnsureSuccessStatusCode();

        using JsonDocument json = JsonDocument.Parse(await response.Content.ReadAsStringAsync(cancellationToken));
        _token = json.RootElement.GetProperty("access_token").GetString()!;
        // Umbraco access tokens last an hour.
        _expires = DateTime.UtcNow.AddHours(1);
        return _token;
    }
}
