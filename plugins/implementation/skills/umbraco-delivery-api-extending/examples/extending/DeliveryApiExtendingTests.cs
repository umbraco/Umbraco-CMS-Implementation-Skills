using System.Net;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DeliveryApi;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Skills.Examples.DeliveryApiExtending;

namespace Umbraco_CMS.Skills.TestHost;

/// <summary>
/// Runtime validation of the umbraco-delivery-api-extending skill on the Clean host (Delivery API on).
///
/// The filter and sort add fields to DeliveryApiContentIndex, which is only populated by a rebuild, so
/// the fixture rebuilds it first: the same step the skill tells users to take after deploying a handler.
/// Clean's `article` items carry an `author` picker and an `articleDate`, which the example maps the
/// asset placeholders onto.
/// </summary>
[TestFixture]
public class DeliveryApiExtendingTests
{
    private const string Api = "/umbraco/delivery/api/v2";

    private static HttpClient Client => ReferenceSiteFixture.Client;

    private static T Resolve<T>() where T : notnull =>
        ReferenceSiteFixture.Factory.Services.GetRequiredService<T>();

    private static async Task<JsonElement> GetJsonAsync(string url)
    {
        HttpResponseMessage response = await Client.GetAsync(url);
        string body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"{url}: {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static string[] Ids(JsonElement page)
        => page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetString()!).ToArray();

    private static string[] AuthorIds(JsonElement article)
        => article.GetProperty("properties").TryGetProperty("author", out JsonElement author)
           && author.ValueKind == JsonValueKind.Array
            ? author.EnumerateArray().Select(picked => picked.GetProperty("id").GetString()!).ToArray()
            : [];

    private static JsonElement[] Articles = [];
    private static string AuthorKey = string.Empty;

    [OneTimeSetUp]
    public async Task RebuildTheIndexAndPickAnAuthor()
    {
        JsonElement page = await GetJsonAsync($"{Api}/content?filter=contentType:article&take=100");
        Articles = page.GetProperty("items").EnumerateArray().ToArray();
        AuthorKey = Articles.SelectMany(AuthorIds).GroupBy(id => id).OrderByDescending(group => group.Count()).First().Key;

        await Resolve<IIndexRebuilder>().RebuildIndexAsync(
            Constants.UmbracoIndexes.DeliveryApiContentIndexName, delay: TimeSpan.Zero, useBackgroundThread: false);

        // Wait until every article by the author answers, rather than for a fixed time. The rebuild
        // indexes in batches, so the first match can arrive before the last one does.
        int expected = ArticlesBy(AuthorKey).Length;
        int indexed = 0;
        DateTime deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline)
        {
            JsonElement filtered = await GetJsonAsync($"{Api}/content?filter=author:{AuthorKey}&take=100");
            indexed = filtered.GetProperty("total").GetInt32();
            if (indexed >= expected)
            {
                return;
            }

            await Task.Delay(500);
        }

        Assert.Fail($"DeliveryApiContentIndex returned {indexed} of {expected} articles by the author after a rebuild");
    }

    private static string[] ArticlesBy(params string[] authorKeys)
        => Articles.Where(article => AuthorIds(article).Intersect(authorKeys).Any())
            .Select(article => article.GetProperty("id").GetString()!).ToArray();

    [Test]
    public async Task The_filter_returns_exactly_the_items_that_picked_the_key()
    {
        JsonElement page = await GetJsonAsync($"{Api}/content?filter=author:{AuthorKey}&take=100");

        Assert.That(Ids(page), Is.EquivalentTo(ArticlesBy(AuthorKey)));
    }

    [Test]
    public async Task The_filter_matches_an_upper_case_key()
    {
        JsonElement page = await GetJsonAsync($"{Api}/content?filter=author:{AuthorKey.ToUpperInvariant()}&take=100");

        Assert.That(Ids(page), Is.EquivalentTo(ArticlesBy(AuthorKey)));
    }

    [Test]
    public async Task Several_keys_are_an_or()
    {
        // A key nobody picked: an AND would return nothing, an OR returns the author's items.
        JsonElement page = await GetJsonAsync($"{Api}/content?filter=author:{AuthorKey},{Guid.NewGuid()}&take=100");

        Assert.That(Ids(page), Is.EquivalentTo(ArticlesBy(AuthorKey)));
    }

    [TestCase("asc")]
    [TestCase("desc")]
    public async Task The_sort_orders_by_the_date_property(string direction)
    {
        JsonElement page = await GetJsonAsync($"{Api}/content?filter=contentType:article&sort=articleDate:{direction}&take=100");

        DateTime[] dates = page.GetProperty("items").EnumerateArray()
            .Select(item => item.GetProperty("properties").GetProperty("articleDate").GetDateTime())
            .ToArray();
        Assert.That(dates, Has.Length.GreaterThan(1));
        Assert.That(dates, direction == "asc" ? Is.Ordered.Ascending : Is.Ordered.Descending);
    }

    [Test]
    public void The_filter_indexes_the_published_value_not_the_draft()
    {
        IContentService contentService = Resolve<IContentService>();
        string articleKey = ArticlesBy(AuthorKey).First();
        IContent article = contentService.GetById(Guid.Parse(articleKey))!;
        string other = contentService.GetRootContent().First().Key.ToString("D");

        // A draft edit, never saved: the index handler must still report the published picker value.
        article.SetValue("author", Udi.Create(Constants.UdiEntityType.Document, Guid.Parse(other)).ToString());
        IndexFieldValue[] values = new AuthorFilter().GetFieldValues(article, null).ToArray();

        Assert.That(values.Single().Values, Does.Contain(AuthorKey));
        Assert.That(values.Single().Values, Does.Not.Contain(other));
    }

    private static int LegacyId(string key) => Resolve<IContentService>().GetById(Guid.Parse(key))!.Id;

    [Test]
    public async Task The_endpoint_returns_the_same_item_as_the_built_in_one()
    {
        string key = Articles.First().GetProperty("id").GetString()!;

        JsonElement custom = await GetJsonAsync($"{Api}/skills-example/legacy/{LegacyId(key)}");
        JsonElement builtIn = await GetJsonAsync($"{Api}/content/item/{key}");

        Assert.That(custom.GetProperty("id").GetString(), Is.EqualTo(key));
        Assert.That(custom.GetProperty("route").GetRawText(), Is.EqualTo(builtIn.GetProperty("route").GetRawText()));
    }

    [Test]
    public async Task The_endpoint_honours_expand()
    {
        string key = ArticlesBy(AuthorKey).First();

        JsonElement item = await GetJsonAsync($"{Api}/skills-example/legacy/{LegacyId(key)}?expand=properties[author]");

        JsonElement author = item.GetProperty("properties").GetProperty("author")[0];
        Assert.That(author.GetProperty("properties").EnumerateObject().Any(), Is.True);
    }

    [Test]
    public async Task The_endpoint_returns_404_for_an_unknown_id()
    {
        HttpResponseMessage response = await Client.GetAsync($"{Api}/skills-example/legacy/987654");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.NotFound));
    }

    [Test]
    public async Task The_endpoint_refuses_member_protected_content()
    {
        IContentService contentService = Resolve<IContentService>();
        IPublicAccessService publicAccessService = Resolve<IPublicAccessService>();
        string key = Articles.Last().GetProperty("id").GetString()!;
        IContent article = contentService.GetById(Guid.Parse(key))!;
        IContent home = contentService.GetRootContent().First();

        var entry = new PublicAccessEntry(
            article,
            home,
            home,
            [new PublicAccessRule { RuleType = Constants.Conventions.PublicAccess.MemberRoleRuleType, RuleValue = "skills-example-members" }]);
        Assert.That(publicAccessService.Save(entry).Success, Is.True);
        try
        {
            HttpResponseMessage custom = await Client.GetAsync($"{Api}/skills-example/legacy/{article.Id}");
            HttpResponseMessage builtIn = await Client.GetAsync($"{Api}/content/item/{key}");

            Assert.That(custom.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
            Assert.That(builtIn.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized), "the built-in endpoint is the reference");
        }
        finally
        {
            // With member authorization on (the protected-content example turns it on in this host),
            // DeliveryApiContentIndex records whether each item is protected and applies public access
            // changes on a background queue. Wait for the protection to reach the index before removing
            // it, then for its removal, so the filter tests that follow don't query a protected copy.
            bool indexed = Resolve<IOptions<DeliveryApiSettings>>().Value.MemberAuthorizationIsEnabled();
            if (indexed)
            {
                await WaitUntilListedAsync(key, listed: false);
            }

            publicAccessService.Delete(entry);
            if (indexed)
            {
                await WaitUntilListedAsync(key, listed: true);
            }
        }
    }

    private static async Task WaitUntilListedAsync(string key, bool listed)
    {
        DateTime deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            JsonElement page = await GetJsonAsync($"{Api}/content?filter=contentType:article&take=100");
            if (Ids(page).Contains(key) == listed)
            {
                return;
            }

            await Task.Delay(200);
        }

        Assert.Fail($"{key} was still {(listed ? "missing from" : "in")} the anonymous article list after 30 seconds");
    }

    [Test]
    public void The_value_converter_is_registered_by_type_scanning()
    {
        Assert.That(Resolve<PropertyValueConverterCollection>().OfType<KeyPickerValueConverter>().Count(), Is.EqualTo(1));
    }

    [Test]
    public async Task The_value_converter_expands_only_when_asked()
    {
        KeyPickerValueConverter converter = Resolve<PropertyValueConverterCollection>().OfType<KeyPickerValueConverter>().Single();
        string articleKey = ArticlesBy(AuthorKey).First();
        IPublishedContent article = (await Resolve<IPublishedContentCache>().GetByIdAsync(Guid.Parse(articleKey)))!;
        IPublishedPropertyType propertyType = article.ContentType.GetPropertyType("title")!;

        // The API cache reads the request's preview state, so the conversion runs inside a request scope.
        // Routes are built through the UmbracoContext, as in a real request.
        IHttpContextAccessor accessor = Resolve<IHttpContextAccessor>();
        using IServiceScope scope = ReferenceSiteFixture.Factory.Services.CreateScope();
        HttpContext? previous = accessor.HttpContext;
        accessor.HttpContext = new DefaultHttpContext { RequestServices = scope.ServiceProvider };
        accessor.HttpContext.Request.Scheme = "https";
        accessor.HttpContext.Request.Host = new HostString("localhost");
        using UmbracoContextReference umbracoContext = Resolve<IUmbracoContextFactory>().EnsureUmbracoContext();
        try
        {
            object? inter = converter.ConvertSourceToIntermediate(article, propertyType, AuthorKey, preview: false);
            var shallow = (PickedItem?)converter.ConvertIntermediateToDeliveryApiObject(
                article, propertyType, PropertyCacheLevel.Element, inter, preview: false, expanding: false);
            var expanded = (PickedItem?)converter.ConvertIntermediateToDeliveryApiObject(
                article, propertyType, PropertyCacheLevel.Element, inter, preview: false, expanding: true);

            Assert.That(shallow!.Id, Is.EqualTo(Guid.Parse(AuthorKey)));
            Assert.That(shallow.Name, Is.Null);
            Assert.That(expanded!.Name, Is.Not.Null.And.Not.Empty);
            Assert.That(expanded.Route!.Path, Does.StartWith("/authors/"));
        }
        finally
        {
            accessor.HttpContext = previous;
        }
    }
}
