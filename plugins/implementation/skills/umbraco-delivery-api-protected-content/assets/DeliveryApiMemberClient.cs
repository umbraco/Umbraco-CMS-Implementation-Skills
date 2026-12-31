using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;

namespace <Namespace>;

// Goes in the application that CALLS Umbraco (a back end, a worker, a server-rendered front end),
// not in the Umbraco site. Needs only Microsoft.Extensions.Http, which ASP.NET Core already includes.
//
// Usage:
//   builder.Services.AddUmbracoDeliveryApiMemberClient(builder.Configuration.GetSection("UmbracoDeliveryApi"));
//   HttpClient api = httpClientFactory.CreateClient(DeliveryApiMemberClient.HttpClientName);
//   await api.GetAsync("/umbraco/delivery/api/v2/content/item/{key}");

public sealed class DeliveryApiMemberClientOptions
{
    /// <summary>The Umbraco site, for example https://cms.example.com.</summary>
    public Uri? BaseUrl { get; set; }

    /// <summary>The ClientId from Umbraco's AssociatedMembers, with or without the umbraco-member- prefix.</summary>
    public string ClientId { get; set; } = string.Empty;

    /// <summary>The matching ClientSecret. Keep it in a secret store, not in appsettings.json.</summary>
    public string ClientSecret { get; set; } = string.Empty;
}

public static class DeliveryApiMemberClient
{
    /// <summary>The named HttpClient that carries the API member's token.</summary>
    public const string HttpClientName = "UmbracoDeliveryApi";

    internal const string TokenHttpClientName = "UmbracoDeliveryApiToken";

    public static IHttpClientBuilder AddUmbracoDeliveryApiMemberClient(this IServiceCollection services, IConfiguration section)
    {
        services.Configure<DeliveryApiMemberClientOptions>(section);
        services.TryAddSingleton(TimeProvider.System);
        services.TryAddSingleton<DeliveryApiMemberTokenProvider>();
        services.TryAddTransient<DeliveryApiMemberAuthorizationHandler>();
        services.AddHttpClient(TokenHttpClientName);

        return services
            .AddHttpClient(HttpClientName, (provider, client) =>
                client.BaseAddress = provider.GetRequiredService<IOptions<DeliveryApiMemberClientOptions>>().Value.BaseUrl)
            .AddHttpMessageHandler<DeliveryApiMemberAuthorizationHandler>();
    }
}

/// <summary>
/// Exchanges the API member's client credentials for an access token and reuses it until shortly
/// before it expires. Registered as a singleton, so every request shares one token.
/// </summary>
public sealed class DeliveryApiMemberTokenProvider(
    IHttpClientFactory httpClientFactory,
    IOptions<DeliveryApiMemberClientOptions> options,
    TimeProvider timeProvider)
{
    // Umbraco registers each client as umbraco-member-<ClientId>; the token request must use that name.
    private const string ClientIdPrefix = "umbraco-member-";
    private const string TokenPath = "/umbraco/delivery/api/v1/security/member/token";

    private readonly SemaphoreSlim _lock = new(1, 1);
    private string? _accessToken;
    private DateTimeOffset _renewAt = DateTimeOffset.MinValue;

    public async Task<string> GetAccessTokenAsync(CancellationToken cancellationToken = default)
    {
        string? current = _accessToken;
        if (current is not null && timeProvider.GetUtcNow() < _renewAt)
        {
            return current;
        }

        await _lock.WaitAsync(cancellationToken);
        try
        {
            if (_accessToken is not null && timeProvider.GetUtcNow() < _renewAt)
            {
                return _accessToken;
            }

            DeliveryApiMemberClientOptions settings = options.Value;
            Uri baseUrl = settings.BaseUrl
                ?? throw new InvalidOperationException("DeliveryApiMemberClientOptions.BaseUrl is not set.");
            string clientId = settings.ClientId.StartsWith(ClientIdPrefix, StringComparison.Ordinal)
                ? settings.ClientId
                : ClientIdPrefix + settings.ClientId;

            using var request = new HttpRequestMessage(HttpMethod.Post, new Uri(baseUrl, TokenPath))
            {
                Content = new FormUrlEncodedContent(new Dictionary<string, string>
                {
                    ["grant_type"] = "client_credentials",
                    ["client_id"] = clientId,
                    ["client_secret"] = settings.ClientSecret,
                }),
            };

            HttpClient client = httpClientFactory.CreateClient(DeliveryApiMemberClient.TokenHttpClientName);
            using HttpResponseMessage response = await client.SendAsync(request, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync(cancellationToken);
                throw new HttpRequestException(
                    $"Umbraco refused the client credentials for {clientId} ({(int)response.StatusCode}): {error}",
                    null,
                    response.StatusCode);
            }

            TokenResponse token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken)
                ?? throw new HttpRequestException("Umbraco returned an empty token response.");

            // The lifetime is Umbraco:CMS:Global:TimeOut / 4 (five minutes by default), so read
            // expires_in rather than assuming an hour, and renew a little early.
            TimeSpan lifetime = TimeSpan.FromSeconds(token.ExpiresIn);
            TimeSpan margin = TimeSpan.FromSeconds(Math.Min(30, lifetime.TotalSeconds / 10));
            _renewAt = timeProvider.GetUtcNow() + lifetime - margin;
            _accessToken = token.AccessToken;
            return token.AccessToken;
        }
        finally
        {
            _lock.Release();
        }
    }

    /// <summary>Drops a token Umbraco no longer accepts, so the next call fetches a new one.</summary>
    public void Discard(string accessToken) => Interlocked.CompareExchange(ref _accessToken, null, accessToken);

    private sealed class TokenResponse
    {
        [JsonPropertyName("access_token")]
        public string AccessToken { get; set; } = string.Empty;

        [JsonPropertyName("expires_in")]
        public int ExpiresIn { get; set; }
    }
}

/// <summary>
/// Adds "Authorization: Bearer {token}" to every request. Umbraco revokes a member's tokens when its
/// member groups change or it is locked out or unapproved, so a 401 is retried once with a new token.
/// </summary>
public sealed class DeliveryApiMemberAuthorizationHandler(DeliveryApiMemberTokenProvider tokens) : DelegatingHandler
{
    protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
    {
        string token = await tokens.GetAccessTokenAsync(cancellationToken);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        HttpResponseMessage response = await base.SendAsync(request, cancellationToken);
        if (response.StatusCode != HttpStatusCode.Unauthorized)
        {
            return response;
        }

        // Delivery API requests are GETs with no body, so the same request can be sent again.
        response.Dispose();
        tokens.Discard(token);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", await tokens.GetAccessTokenAsync(cancellationToken));
        return await base.SendAsync(request, cancellationToken);
    }
}
