using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Routing;

namespace <Namespace>;

/// <summary>
/// Settings for the external preview environment, bound from the "ExternalPreview" section of
/// appsettings. Set SigningSecret from a secret store, never in a committed file.
/// </summary>
public sealed class ExternalPreviewSettings
{
    public const string SectionName = "ExternalPreview";

    /// <summary>The head's preview route, e.g. https://preview.example.com/api/preview.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>
    /// Shared with the head so it can verify the link. Never the Delivery API key: this URL is
    /// opened in the editor's browser and lands in its history.
    /// </summary>
    public string? SigningSecret { get; set; }

    public int LinkLifetimeMinutes { get; set; } = 10;
}

/// <summary>
/// Builds the "Save and preview" URL for an external (headless) preview environment. It produces
/// preview URLs only: GetUrl returns null, so public URLs still come from Umbraco's own providers.
/// Inert until ExternalPreview:BaseUrl and ExternalPreview:SigningSecret are both set.
/// </summary>
public sealed class ExternalPreviewUrlProvider : IUrlProvider
{
    // Must match meta.urlProviderAlias in the previewOption manifest (umbraco-package.json).
    public const string ProviderAlias = "<PreviewProviderAlias>";

    private readonly IOptionsMonitor<ExternalPreviewSettings> _settings;

    public ExternalPreviewUrlProvider(IOptionsMonitor<ExternalPreviewSettings> settings)
        => _settings = settings;

    public string Alias => ProviderAlias;

    public UrlInfo? GetUrl(IPublishedContent content, UrlMode mode, string? culture, Uri current) => null;

    public IEnumerable<UrlInfo> GetOtherUrls(int id, Uri current) => [];

    public Task<UrlInfo?> GetPreviewUrlAsync(IContent content, string? culture, string? segment)
    {
        ExternalPreviewSettings settings = _settings.CurrentValue;
        if (string.IsNullOrWhiteSpace(settings.BaseUrl) || string.IsNullOrWhiteSpace(settings.SigningSecret))
        {
            return Task.FromResult<UrlInfo?>(null);
        }

        long expires = DateTimeOffset.UtcNow.AddMinutes(settings.LinkLifetimeMinutes).ToUnixTimeSeconds();
        string id = content.Key.ToString("D");
        string signature = Sign(id, culture, segment, expires, settings.SigningSecret);

        var url = new Uri(
            $"{settings.BaseUrl}?id={id}"
            + $"&culture={Uri.EscapeDataString(culture ?? string.Empty)}"
            + $"&segment={Uri.EscapeDataString(segment ?? string.Empty)}"
            + $"&expires={expires}&signature={signature}");

        return Task.FromResult<UrlInfo?>(new UrlInfo(url, Alias, culture, message: null, isExternal: true));
    }

    /// <summary>
    /// HMAC-SHA256 over "id|culture|segment|expires", base64url without padding. The head recomputes
    /// it with the same secret, rejects a mismatch or an expired link, and only then calls the
    /// Delivery API server-side with the Preview and Api-Key headers.
    /// </summary>
    public static string Sign(string id, string? culture, string? segment, long expires, string secret)
    {
        byte[] payload = Encoding.UTF8.GetBytes($"{id}|{culture}|{segment}|{expires}");
        byte[] hash = HMACSHA256.HashData(Encoding.UTF8.GetBytes(secret), payload);
        return Convert.ToBase64String(hash).TrimEnd('=').Replace('+', '-').Replace('/', '_');
    }
}
