using System.Net;
using System.Reflection;
using System.Text.Json;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Core.Services;
using Umbraco.Skills.Examples.DeliveryApiSetup;

namespace Umbraco_CMS.Skills.TestHost;

/// <summary>
/// Runtime validation of the umbraco-delivery-api-setup skill against the Clean host, which has the
/// Content Delivery API enabled (public, no API key, Media Delivery API off).
///
///  - Every request in assets/delivery-api.http is sent as written. Content requests must return
///    content; the media and preview requests must return 401 here, which is the skill's claim about
///    a site without DeliveryApi:Media:Enabled and without DeliveryApi:ApiKey.
///  - The v1 expand syntax the docs' media sample uses is shown to be silently ignored on v2.
///  - assets/appsettings.DeliveryApi.json binds strictly into Umbraco's DeliveryApiSettings (Bound).
///  - The preview URL provider is registered, inert when unconfigured, and signs its links.
/// </summary>
[TestFixture]
public class DeliveryApiSetupTests
{
    private static readonly Assembly ExampleAssembly = typeof(ExternalPreviewUrlProvider).Assembly;

    private static HttpClient Client => ReferenceSiteFixture.Client;

    private static T Resolve<T>() where T : notnull =>
        ReferenceSiteFixture.Factory.Services.GetRequiredService<T>();

    private static string ReadAsset(string name)
    {
        using Stream stream = ExampleAssembly.GetManifestResourceStream(name)
            ?? throw new InvalidOperationException($"Embedded asset '{name}' not found");
        using var reader = new StreamReader(stream);
        return reader.ReadToEnd();
    }

    private sealed record HttpFileRequest(string Title, string Path, Dictionary<string, string> Headers);

    /// <summary>Parses the .http asset: "### title", a "GET {{host}}/..." line, then header lines.</summary>
    private static List<HttpFileRequest> ParseHttpFile()
    {
        var requests = new List<HttpFileRequest>();
        string? title = null;
        string? path = null;
        var headers = new Dictionary<string, string>();

        void Flush()
        {
            if (title is not null && path is not null)
            {
                requests.Add(new HttpFileRequest(title, path, headers));
            }

            path = null;
            headers = [];
        }

        foreach (string raw in ReadAsset("delivery-api.http").Split('\n'))
        {
            string line = raw.TrimEnd('\r');
            if (line.StartsWith("###"))
            {
                Flush();
                title = line.TrimStart('#').Trim();
            }
            else if (line.StartsWith("GET "))
            {
                path = line["GET ".Length..].Replace("{{host}}", string.Empty).Trim();
            }
            else if (path is not null && line.Contains(':') && !line.StartsWith('#'))
            {
                int colon = line.IndexOf(':');
                headers[line[..colon].Trim()] = line[(colon + 1)..].Trim().Replace("{{apiKey}}", "not-a-configured-key");
            }
        }

        Flush();
        return requests;
    }

    private static async Task<(HttpStatusCode Status, string Body)> SendAsync(HttpFileRequest request)
    {
        using var message = new HttpRequestMessage(HttpMethod.Get, request.Path);
        foreach ((string name, string value) in request.Headers)
        {
            message.Headers.TryAddWithoutValidation(name, value);
        }

        using HttpResponseMessage response = await Client.SendAsync(message);
        return (response.StatusCode, await response.Content.ReadAsStringAsync());
    }

    private static HttpFileRequest Find(string titleStart) =>
        ParseHttpFile().Single(r => r.Title.StartsWith(titleStart, StringComparison.Ordinal));

    [Test]
    public void The_http_file_has_no_unsubstituted_placeholders()
    {
        List<HttpFileRequest> requests = ParseHttpFile();

        var token = new System.Text.RegularExpressions.Regex("<[A-Za-z][A-Za-z0-9_]*>");
        Assert.That(requests, Has.Count.GreaterThanOrEqualTo(8));
        Assert.That(
            requests.SelectMany(r => r.Headers.Values.Prepend(r.Path)).Where(text => token.IsMatch(text)),
            Is.Empty);
    }

    [Test]
    public async Task Every_content_request_in_the_http_file_returns_content()
    {
        foreach (HttpFileRequest request in ParseHttpFile().Where(r =>
                     !r.Path.Contains("/media") && !r.Headers.ContainsKey("Preview")))
        {
            (HttpStatusCode status, string body) = await SendAsync(request);

            Assert.That(status, Is.EqualTo(HttpStatusCode.OK), $"'{request.Title}' {request.Path}: {body}");
            using JsonDocument doc = JsonDocument.Parse(body);
            bool hasContent = doc.RootElement.TryGetProperty("items", out JsonElement items)
                ? items.GetArrayLength() > 0
                : doc.RootElement.TryGetProperty("id", out _);
            Assert.That(hasContent, $"'{request.Title}' returned no content: {body}");
        }
    }

    [Test]
    public async Task Media_requests_return_401_when_the_Media_Delivery_API_is_not_enabled()
    {
        (HttpStatusCode status, _) = await SendAsync(Find("Media at the root"));

        Assert.That(status, Is.EqualTo(HttpStatusCode.Unauthorized),
            "the Clean host leaves DeliveryApi:Media:Enabled false; the skill says that shows as 401, not 404");
    }

    [Test]
    public async Task Preview_requests_return_401_without_a_configured_api_key()
    {
        (HttpStatusCode status, _) = await SendAsync(Find("Draft content"));

        Assert.That(status, Is.EqualTo(HttpStatusCode.Unauthorized),
            "the skill says Preview: true without a valid key is refused, not answered with published content");
    }

    [Test]
    public async Task Fields_limits_the_properties_to_the_ones_listed()
    {
        (_, string body) = await SendAsync(Find("Items of one content type"));

        using JsonDocument doc = JsonDocument.Parse(body);
        foreach (JsonElement item in doc.RootElement.GetProperty("items").EnumerateArray())
        {
            string[] keys = item.GetProperty("properties").EnumerateObject().Select(p => p.Name).ToArray();
            Assert.That(keys, Is.SubsetOf(new[] { "title", "author" }));
            Assert.That(item.TryGetProperty("route", out _), "fields only limits properties; route stays");
        }
    }

    private static JsonElement FirstPickedItemProperties(string body)
    {
        using JsonDocument doc = JsonDocument.Parse(body);
        JsonElement picked = doc.RootElement.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("properties").GetProperty("author"))
            .First(author => author.ValueKind == JsonValueKind.Array && author.GetArrayLength() > 0);
        return picked[0].GetProperty("properties").Clone();
    }

    [Test]
    public async Task Expand_with_the_v2_syntax_includes_the_picked_items_properties()
    {
        (_, string body) = await SendAsync(Find("Expand a picker so"));

        JsonElement author = FirstPickedItemProperties(body);
        Assert.That(author.EnumerateObject().Any(), Is.True);

        // The skill says a picked media item carries its url without being expanded itself.
        JsonElement image = author.GetProperty("mainImage")[0];
        Assert.That(image.GetProperty("url").GetString(), Does.StartWith("/media/"));
        Assert.That(image.GetProperty("properties").EnumerateObject().Any(), Is.False);
    }

    [Test]
    public async Task Fields_reaches_into_an_expanded_picker()
    {
        (_, string body) = await SendAsync(Find("Expand a picker and keep"));

        string[] keys = FirstPickedItemProperties(body).EnumerateObject().Select(p => p.Name).ToArray();
        Assert.That(keys, Is.EquivalentTo(new[] { "title" }));
    }

    [Test]
    public async Task The_v1_expand_syntax_is_silently_ignored_on_v2()
    {
        string body = await Client.GetStringAsync(
            "/umbraco/delivery/api/v2/content?filter=contentType:article&expand=property:author&take=10");

        Assert.That(FirstPickedItemProperties(body).EnumerateObject().Any(), Is.False,
            "expand=property:alias is the v1 syntax (still in the docs' media sample); v2 returns 200 and expands nothing");
    }

    [Test]
    public void The_appsettings_block_binds_strictly_into_DeliveryApiSettings()
    {
        IConfiguration config = new ConfigurationBuilder()
            .AddJsonStream(new MemoryStream(System.Text.Encoding.UTF8.GetBytes(ReadAsset("appsettings.DeliveryApi.json"))))
            .Build();

        DeliveryApiSettings? settings = config.GetSection("Umbraco:CMS:DeliveryApi")
            .Get<DeliveryApiSettings>(o => o.ErrorOnUnknownConfiguration = true);

        Assert.That(settings, Is.Not.Null);
        Assert.That(settings!.Enabled, Is.True);
        Assert.That(settings.Media.Enabled, Is.True);
        Assert.That(settings.DisallowedContentTypeAliases, Does.Contain("xMLSitemap"));
    }

    [Test]
    public void Strict_binding_rejects_a_misspelt_key()
    {
        IConfiguration config = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["Umbraco:CMS:DeliveryApi:MediaEnabled"] = "true" })
            .Build();

        Assert.Throws<InvalidOperationException>(() =>
            config.GetSection("Umbraco:CMS:DeliveryApi").Get<DeliveryApiSettings>(o => o.ErrorOnUnknownConfiguration = true));
    }

    [Test]
    public void The_manifest_points_the_preview_option_at_the_provider()
    {
        using JsonDocument doc = JsonDocument.Parse(ReadAsset("umbraco-package.json"));
        JsonElement extension = doc.RootElement.GetProperty("extensions")[0];

        Assert.That(extension.GetProperty("type").GetString(), Is.EqualTo("workspaceActionMenuItem"));
        Assert.That(extension.GetProperty("kind").GetString(), Is.EqualTo("previewOption"));
        Assert.That(extension.GetProperty("forWorkspaceActions").GetString(),
            Is.EqualTo("Umb.WorkspaceAction.Document.SaveAndPreview"));
        Assert.That(extension.GetProperty("meta").GetProperty("urlProviderAlias").GetString(),
            Is.EqualTo(ExternalPreviewUrlProvider.ProviderAlias));
    }

    private static async Task<IContent> BlogNodeAsync()
    {
        string body = await Client.GetStringAsync("/umbraco/delivery/api/v2/content/item/blog/");
        using JsonDocument doc = JsonDocument.Parse(body);
        Guid key = doc.RootElement.GetProperty("id").GetGuid();
        return Resolve<IContentService>().GetById(key) ?? throw new InvalidOperationException("blog node not found");
    }

    [Test]
    public async Task The_provider_is_registered_and_inert_until_configured()
    {
        IUrlProvider provider = Resolve<UrlProviderCollection>().Single(p => p.Alias == ExternalPreviewUrlProvider.ProviderAlias);

        Assert.That(await provider.GetPreviewUrlAsync(await BlogNodeAsync(), null, null), Is.Null);

        // Public URLs still come from Umbraco's own providers.
        HttpResponseMessage page = await Client.GetAsync("/blog/");
        Assert.That(page.StatusCode, Is.EqualTo(HttpStatusCode.OK));
    }

    private sealed class FixedOptions<T>(T value) : IOptionsMonitor<T>
    {
        public T CurrentValue => value;

        public T Get(string? name) => value;

        public IDisposable? OnChange(Action<T, string?> listener) => null;
    }

    [Test]
    public async Task A_configured_provider_returns_an_external_signed_link_without_the_api_key()
    {
        const string secret = "test-signing-secret";
        var provider = new ExternalPreviewUrlProvider(new FixedOptions<ExternalPreviewSettings>(new ExternalPreviewSettings
        {
            BaseUrl = "https://preview.example.com/api/preview",
            SigningSecret = secret,
        }));
        IContent blog = await BlogNodeAsync();

        UrlInfo? info = await provider.GetPreviewUrlAsync(blog, "en-US", null);

        Assert.That(info, Is.Not.Null);
        Assert.That(info!.IsExternal, Is.True);
        Assert.That(info.Provider, Is.EqualTo(ExternalPreviewUrlProvider.ProviderAlias));

        Dictionary<string, string> query = info.Url!.Query.TrimStart('?').Split('&')
            .Select(pair => pair.Split('=', 2))
            .ToDictionary(pair => pair[0], pair => Uri.UnescapeDataString(pair[1]));
        Assert.That(info.Url.GetLeftPart(UriPartial.Path), Is.EqualTo("https://preview.example.com/api/preview"));
        Assert.That(query["id"], Is.EqualTo(blog.Key.ToString("D")));
        Assert.That(long.Parse(query["expires"]), Is.GreaterThan(DateTimeOffset.UtcNow.ToUnixTimeSeconds()));
        Assert.That(query["signature"], Is.EqualTo(
            ExternalPreviewUrlProvider.Sign(query["id"], "en-US", string.Empty, long.Parse(query["expires"]), secret)));
        Assert.That(query.Keys, Has.None.EqualTo("apiKey").IgnoreCase.And.None.EqualTo("api-key").IgnoreCase);
    }
}
