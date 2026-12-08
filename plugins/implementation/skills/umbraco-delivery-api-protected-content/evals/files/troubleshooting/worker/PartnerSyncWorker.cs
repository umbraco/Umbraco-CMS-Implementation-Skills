using System.Text.Json;

namespace Acme.PartnerSync;

public sealed class PartnerSyncWorker(
    IHttpClientFactory httpClientFactory,
    UmbracoTokenCache tokens,
    IConfiguration configuration,
    ILogger<PartnerSyncWorker> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        HttpClient client = httpClientFactory.CreateClient();
        string baseUrl = configuration["Umbraco:BaseUrl"]!;
        int skip = 0;
        while (!stoppingToken.IsCancellationRequested)
        {
            using var request = new HttpRequestMessage(
                HttpMethod.Get,
                $"{baseUrl}/umbraco/delivery/api/v2/content?filter=contentType:partnerResource&skip={skip}&take=20");
            request.Headers.Add("Authentication", $"Bearer {await tokens.GetTokenAsync(stoppingToken)}");

            HttpResponseMessage response = await client.SendAsync(request, stoppingToken);
            response.EnsureSuccessStatusCode();
            using JsonDocument page = JsonDocument.Parse(await response.Content.ReadAsStringAsync(stoppingToken));
            JsonElement items = page.RootElement.GetProperty("items");
            if (items.GetArrayLength() == 0)
            {
                break;
            }

            foreach (JsonElement item in items.EnumerateArray())
            {
                string key = item.GetProperty("id").GetString()!;
                HttpResponseMessage detail = await client.SendAsync(
                    new HttpRequestMessage(HttpMethod.Get, $"{baseUrl}/umbraco/delivery/api/v2/content/item/{key}?expand=properties[$all]")
                    {
                        Headers = { { "Authentication", $"Bearer {await tokens.GetTokenAsync(stoppingToken)}" } },
                    },
                    stoppingToken);
                logger.LogInformation("{Key}: {Status}", key, detail.StatusCode);
                // Pushing to the search provider happens here.
            }

            skip += 20;
        }
    }
}
