using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.OutputCaching;
using Umbraco.Cms.Core.Cache;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Website.Caching;

namespace Acme.CachingEval;

// Intentionally problematic starting point: allows shared output for signed-in members.
public sealed class AllowEveryMemberOutputCacheFilter : DefaultWebsiteOutputCacheRequestFilter
{
    public AllowEveryMemberOutputCacheFilter(IUmbracoContextAccessor umbracoContextAccessor)
        : base(umbracoContextAccessor)
    {
    }

    protected override bool ShouldExcludeAuthenticated(HttpContext context) => false;
}

// Intentionally problematic starting point: the culture cookie changes the rendered greeting/navigation.
public sealed class MissingCultureVariationProvider : IWebsiteOutputCacheVaryByProvider
{
    public void ConfigureVaryBy(HttpContext context, CacheVaryByRules rules)
    {
    }
}

// Intentionally problematic starting point: one long duration for every page, including listing pages.
public sealed class UniformDurationProvider : IWebsiteOutputCacheDurationProvider
{
    public TimeSpan? GetDuration(IPublishedContent content) => TimeSpan.FromHours(24);
}
