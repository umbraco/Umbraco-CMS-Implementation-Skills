using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PublishedCache;

namespace Contoso.Web.Services;

public class TagFeedService
{
    private readonly ITagQuery _tagQuery;
    private readonly IPublishedContentQuery _contentQuery;

    public TagFeedService(ITagQuery tagQuery, IPublishedContentQuery contentQuery)
    {
        _tagQuery = tagQuery;
        _contentQuery = contentQuery;
    }

    // Pages tagged with the given tag, for the "/tags/{tag}" listing.
    public IEnumerable<IPublishedContent> GetTagged(string tag)
        => _tagQuery.GetContentByTag(tag, "blog");

    // The blog section, so the listing can link back to it.
    public IPublishedContent? GetBlogRoot()
        => _contentQuery.Content(1105);
}
