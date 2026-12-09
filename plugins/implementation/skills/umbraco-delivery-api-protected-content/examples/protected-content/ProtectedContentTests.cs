using System.Net;
using System.Net.Http.Headers;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Http;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Skills.Examples.DeliveryApiProtectedContent;

namespace Umbraco_CMS.Skills.TestHost;

/// <summary>
/// Runtime validation of the umbraco-delivery-api-protected-content skill on the Clean host.
///
/// ExampleHostWiring loads the skill's two appsettings files, so member authorization runs with the
/// configuration users copy. The fixture creates a member group, an API member inside it (the one the
/// server-to-server file names) and one outside it, and protects one of Clean's articles for the group.
/// Requests go over https: Umbraco's sign-in endpoints refuse plain http unless Global:UseHttps is false.
/// </summary>
[TestFixture]
public class ProtectedContentTests
{
    private const string Api = "/umbraco/delivery/api/v2";
    private const string Security = "/umbraco/delivery/api/v1/security/member";
    private const string GroupName = "skills-example-readers";

    // The values the example's .generate.json gives the asset placeholders.
    private const string ClientId = "skills-example-reader";
    private const string ClientSecret = "skills-example-secret-not-a-real-one";
    private const string ApiMemberUserName = "skills-example-api-reader";
    private const string LoginRedirectUrl = "https://front-end.example.test/signin-oidc";
    private const string MemberLoginPath = "/skills-example-member-login";

    private static IServiceProvider Services => ReferenceSiteFixture.Factory.Services;

    private static T Resolve<T>() where T : notnull => Services.GetRequiredService<T>();

    private static HttpClient Https(bool cookies = false) =>
        ReferenceSiteFixture.Factory.CreateClient(new WebApplicationFactoryClientOptions
        {
            BaseAddress = new Uri("https://localhost"),
            AllowAutoRedirect = false,
            HandleCookies = cookies,
        });

    private static string ArticleKey = string.Empty;
    private static string OpenArticleKey = string.Empty;
    private static PublicAccessEntry? Protection;

    [OneTimeSetUp]
    public async Task CreateMembersAndProtectAnArticle()
    {
        using HttpClient client = Https();
        JsonElement page = await GetJsonAsync(client, $"{Api}/content?filter=contentType:article&take=100");
        string[] articles = page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetString()!).ToArray();
        Assert.That(articles, Has.Length.GreaterThan(2), "Clean ships several articles");
        ArticleKey = articles.First();
        OpenArticleKey = articles[1];

        RemoveLeftovers();

        IMemberGroupService groups = Resolve<IMemberGroupService>();
        await groups.CreateAsync(new MemberGroup { Name = GroupName });

        IMemberService members = Resolve<IMemberService>();
        foreach (string userName in new[] { ApiMemberUserName, ExampleHostWiringComposer.OutsiderUserName })
        {
            IMember member = members.CreateMemberWithIdentity(userName, $"{userName}@example.test", userName, Constants.Security.DefaultMemberTypeAlias);
            member.IsApproved = true;
            members.Save(member);
        }

        members.AssignRole(ApiMemberUserName, GroupName);

        IContentService contentService = Resolve<IContentService>();
        IContent article = contentService.GetById(Guid.Parse(ArticleKey))!;
        IContent home = contentService.GetRootContent().First();
        Protection = new PublicAccessEntry(
            article,
            home,
            home,
            [new PublicAccessRule { RuleType = Constants.Conventions.PublicAccess.MemberRoleRuleType, RuleValue = GroupName }]);
        Assert.That(Resolve<IPublicAccessService>().Save(Protection).Success, Is.True);

        // Protecting an item re-indexes it in the background; wait until anonymous queries drop it.
        DateTime deadline = DateTime.UtcNow.AddSeconds(60);
        while (DateTime.UtcNow < deadline && (await ArticleIdsAsync(client)).Contains(ArticleKey))
        {
            await Task.Delay(500);
        }
    }

    [OneTimeTearDown]
    public void RemoveMembersAndProtection() => RemoveLeftovers();

    private static void RemoveLeftovers()
    {
        IPublicAccessService publicAccess = Resolve<IPublicAccessService>();
        if (!string.IsNullOrEmpty(ArticleKey))
        {
            IContent? article = Resolve<IContentService>().GetById(Guid.Parse(ArticleKey));
            PublicAccessEntry? entry = article is null ? null : publicAccess.GetEntryForContent(article);
            if (entry is not null)
            {
                publicAccess.Delete(entry);
            }
        }

        IMemberService members = Resolve<IMemberService>();
        foreach (string userName in new[] { ApiMemberUserName, ExampleHostWiringComposer.OutsiderUserName })
        {
            if (members.GetByUsername(userName) is { } member)
            {
                members.Delete(member);
            }
        }

        IMemberGroupService groups = Resolve<IMemberGroupService>();
        if (groups.GetByName(GroupName) is { } group)
        {
            groups.Delete(group);
        }
    }

    private static async Task<JsonElement> GetJsonAsync(HttpClient client, string url, string? bearer = null)
    {
        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        if (bearer is not null)
        {
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", bearer);
        }

        HttpResponseMessage response = await client.SendAsync(request);
        string body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), $"{url}: {body}");
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static async Task<string[]> ArticleIdsAsync(HttpClient client, string? bearer = null)
    {
        JsonElement page = await GetJsonAsync(client, $"{Api}/content?filter=contentType:article&take=100", bearer);
        return page.GetProperty("items").EnumerateArray().Select(item => item.GetProperty("id").GetString()!).ToArray();
    }

    private static async Task<HttpResponseMessage> RequestTokenAsync(HttpClient client, string clientId, string secret) =>
        await client.PostAsync($"{Security}/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "client_credentials",
            ["client_id"] = clientId,
            ["client_secret"] = secret,
        }));

    private static async Task<JsonElement> TokenAsync(string clientId, string secret)
    {
        using HttpClient client = Https();
        HttpResponseMessage response = await RequestTokenAsync(client, clientId, secret);
        string body = await response.Content.ReadAsStringAsync();
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);
        return JsonDocument.Parse(body).RootElement.Clone();
    }

    private static async Task<string> AccessTokenAsync(string clientId = "umbraco-member-" + ClientId, string secret = ClientSecret)
        => (await TokenAsync(clientId, secret)).GetProperty("access_token").GetString()!;

    private static async Task<HttpStatusCode> ItemStatusAsync(string key, string? header = null, string? token = null)
    {
        using HttpClient client = Https();
        using var request = new HttpRequestMessage(HttpMethod.Get, $"{Api}/content/item/{key}");
        if (header is not null)
        {
            request.Headers.TryAddWithoutValidation(header, $"Bearer {token}");
        }

        return (await client.SendAsync(request)).StatusCode;
    }

    // ---- Server to server (client credentials) ----

    [Test]
    public async Task The_token_request_needs_the_prefixed_client_id()
    {
        using HttpClient client = Https();
        HttpResponseMessage asConfigured = await RequestTokenAsync(client, ClientId, ClientSecret);
        HttpResponseMessage prefixed = await RequestTokenAsync(client, "umbraco-member-" + ClientId, ClientSecret);

        Assert.That(asConfigured.IsSuccessStatusCode, Is.False, "Umbraco registers the client as umbraco-member-<ClientId>");
        Assert.That(prefixed.StatusCode, Is.EqualTo(HttpStatusCode.OK), await prefixed.Content.ReadAsStringAsync());
    }

    [Test]
    public async Task The_token_endpoint_refuses_plain_http()
    {
        HttpResponseMessage response = await RequestTokenAsync(ReferenceSiteFixture.Client, "umbraco-member-" + ClientId, ClientSecret);
        string body = await response.Content.ReadAsStringAsync();

        Assert.That(Resolve<IOptions<GlobalSettings>>().Value.UseHttps, Is.True, "the default");
        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest), body);
        Assert.That(body, Does.Contain("HTTPS"));
    }

    [Test]
    public async Task The_access_token_lasts_a_quarter_of_the_global_timeout_not_an_hour()
    {
        JsonElement token = await TokenAsync("umbraco-member-" + ClientId, ClientSecret);
        TimeSpan timeOut = Resolve<IOptions<GlobalSettings>>().Value.TimeOut;

        Assert.That(token.GetProperty("expires_in").GetInt32(), Is.EqualTo((int)(timeOut.TotalSeconds / 4)).Within(2));
        Assert.That(token.GetProperty("expires_in").GetInt32(), Is.LessThan(3600));
    }

    [Test]
    public async Task Protected_content_needs_the_Authorization_header()
    {
        string token = await AccessTokenAsync();

        Assert.That(await ItemStatusAsync(ArticleKey), Is.EqualTo(HttpStatusCode.Unauthorized), "anonymous");
        Assert.That(await ItemStatusAsync(ArticleKey, "Authentication", token), Is.EqualTo(HttpStatusCode.Unauthorized), "the docs' header name");
        Assert.That(await ItemStatusAsync(ArticleKey, "Authorization", token), Is.EqualTo(HttpStatusCode.OK));
        Assert.That(await ItemStatusAsync(OpenArticleKey), Is.EqualTo(HttpStatusCode.OK), "unprotected content is unchanged");
    }

    [Test]
    public async Task A_member_outside_the_allowed_groups_gets_403()
    {
        string token = await AccessTokenAsync("umbraco-member-" + ExampleHostWiringComposer.OutsiderClientId, ExampleHostWiringComposer.OutsiderClientSecret);

        Assert.That(await ItemStatusAsync(ArticleKey, "Authorization", token), Is.EqualTo(HttpStatusCode.Forbidden));
    }

    [Test]
    public async Task Queries_include_protected_items_only_for_members_allowed_to_see_them()
    {
        using HttpClient client = Https();
        string reader = await AccessTokenAsync();
        string outsider = await AccessTokenAsync("umbraco-member-" + ExampleHostWiringComposer.OutsiderClientId, ExampleHostWiringComposer.OutsiderClientSecret);

        Assert.That(await ArticleIdsAsync(client), Does.Not.Contain(ArticleKey).And.Contain(OpenArticleKey));
        Assert.That(await ArticleIdsAsync(client, outsider), Does.Not.Contain(ArticleKey), "no 403 in a query: the item is left out");
        Assert.That(await ArticleIdsAsync(client, reader), Does.Contain(ArticleKey).And.Contain(OpenArticleKey));
    }

    [Test]
    public async Task One_protected_item_fails_a_whole_items_request()
    {
        using HttpClient client = Https();
        HttpResponseMessage response = await client.GetAsync($"{Api}/content/items?id={OpenArticleKey}&id={ArticleKey}");

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Unauthorized));
    }

    [Test]
    public async Task Changing_the_members_groups_revokes_its_tokens()
    {
        string token = await AccessTokenAsync();
        IMemberService members = Resolve<IMemberService>();
        members.DissociateRole(ApiMemberUserName, GroupName);
        members.AssignRole(ApiMemberUserName, GroupName);

        Assert.That(await ItemStatusAsync(ArticleKey, "Authorization", token), Is.EqualTo(HttpStatusCode.Unauthorized), "the old token is gone");
        Assert.That(await ItemStatusAsync(ArticleKey, "Authorization", await AccessTokenAsync()), Is.EqualTo(HttpStatusCode.OK));
    }

    [Test]
    public async Task The_client_asset_reuses_its_token_and_recovers_from_revocation()
    {
        var tokenRequests = new CountingHandler();
        var services = new ServiceCollection();
        services.AddUmbracoDeliveryApiMemberClient(new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
        {
            ["BaseUrl"] = "https://localhost",
            ["ClientId"] = ClientId,
            ["ClientSecret"] = ClientSecret,
        }).Build()).ConfigurePrimaryHttpMessageHandler(() => ReferenceSiteFixture.Factory.Server.CreateHandler());
        services.AddHttpClient("UmbracoDeliveryApiToken")
            .ConfigurePrimaryHttpMessageHandler(() => ReferenceSiteFixture.Factory.Server.CreateHandler())
            .AddHttpMessageHandler(() => tokenRequests);
        await using ServiceProvider provider = services.BuildServiceProvider();
        HttpClient api = provider.GetRequiredService<IHttpClientFactory>().CreateClient(DeliveryApiMemberClient.HttpClientName);

        Assert.That((await api.GetAsync($"{Api}/content/item/{ArticleKey}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That((await api.GetAsync($"{Api}/content/item/{ArticleKey}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(tokenRequests.Count, Is.EqualTo(1), "the second request reuses the token");

        IMemberService members = Resolve<IMemberService>();
        members.DissociateRole(ApiMemberUserName, GroupName);
        members.AssignRole(ApiMemberUserName, GroupName);

        Assert.That((await api.GetAsync($"{Api}/content/item/{ArticleKey}")).StatusCode, Is.EqualTo(HttpStatusCode.OK));
        Assert.That(tokenRequests.Count, Is.EqualTo(2), "a revoked token is replaced once");
    }

    private sealed class CountingHandler : DelegatingHandler
    {
        public int Count;

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
        {
            Interlocked.Increment(ref Count);
            return base.SendAsync(request, cancellationToken);
        }
    }

    // ---- Member sign-in (authorization code + PKCE) ----

    private static string AuthorizeUrl(string redirectUri, string? challenge) =>
        QueryHelpers.AddQueryString($"{Security}/authorize", new Dictionary<string, string?>
        {
            ["client_id"] = "umbraco-member",
            ["redirect_uri"] = redirectUri,
            ["response_type"] = "code",
            ["code_challenge"] = challenge,
            ["code_challenge_method"] = challenge is null ? null : "S256",
        }.Where(pair => pair.Value is not null).ToDictionary());

    private static (string Verifier, string Challenge) Pkce()
    {
        string verifier = Base64UrlTextEncoder.Encode(RandomNumberGenerator.GetBytes(32));
        string challenge = Base64UrlTextEncoder.Encode(SHA256.HashData(Encoding.ASCII.GetBytes(verifier)));
        return (verifier, challenge);
    }

    [Test]
    public async Task Discovery_lists_the_member_endpoints()
    {
        using HttpClient client = Https();
        JsonElement discovery = await GetJsonAsync(client, "/.well-known/openid-configuration");

        Assert.That(discovery.GetProperty("authorization_endpoint").GetString(), Does.EndWith($"{Security}/authorize"));
        Assert.That(discovery.GetProperty("token_endpoint").GetString(), Does.EndWith($"{Security}/token"));
    }

    [Test]
    public async Task Authorize_rejects_a_redirect_url_that_is_not_configured_and_a_missing_PKCE_challenge()
    {
        using HttpClient client = Https();
        HttpResponseMessage otherRedirect = await client.GetAsync(AuthorizeUrl("https://front-end.example.test/elsewhere", Pkce().Challenge));
        HttpResponseMessage noPkce = await client.GetAsync(AuthorizeUrl(LoginRedirectUrl, null));

        Assert.That(otherRedirect.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
        Assert.That(noPkce.StatusCode, Is.EqualTo(HttpStatusCode.BadRequest));
    }

    [Test]
    public async Task Authorize_sends_a_signed_out_member_to_the_configured_login_page()
    {
        using HttpClient client = Https();
        HttpResponseMessage response = await client.GetAsync(AuthorizeUrl(LoginRedirectUrl, Pkce().Challenge));

        Assert.That(response.StatusCode, Is.EqualTo(HttpStatusCode.Redirect), await response.Content.ReadAsStringAsync());
        Assert.That(response.Headers.Location!.AbsolutePath, Is.EqualTo(MemberLoginPath));
        Assert.That(QueryHelpers.ParseQuery(response.Headers.Location.Query)["ReturnUrl"].ToString(), Does.StartWith($"{Security}/authorize"));
    }

    [Test]
    public async Task A_signed_in_member_completes_the_code_flow_and_reads_protected_content()
    {
        using HttpClient client = Https(cookies: true);
        HttpResponseMessage signIn = await client.PostAsync($"/example/protected-content/sign-in?userName={ApiMemberUserName}", null);
        Assert.That(signIn.StatusCode, Is.EqualTo(HttpStatusCode.NoContent));

        (string verifier, string challenge) = Pkce();
        HttpResponseMessage authorize = await client.GetAsync(AuthorizeUrl(LoginRedirectUrl, challenge));
        Assert.That(authorize.StatusCode, Is.EqualTo(HttpStatusCode.Redirect), await authorize.Content.ReadAsStringAsync());
        Uri callback = authorize.Headers.Location!;
        Assert.That(callback.GetLeftPart(UriPartial.Path), Is.EqualTo(LoginRedirectUrl));
        string code = QueryHelpers.ParseQuery(callback.Query)["code"].ToString();

        HttpResponseMessage tokenResponse = await client.PostAsync($"{Security}/token", new FormUrlEncodedContent(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["client_id"] = "umbraco-member",
            ["code"] = code,
            ["code_verifier"] = verifier,
            ["redirect_uri"] = LoginRedirectUrl,
        }));
        string body = await tokenResponse.Content.ReadAsStringAsync();
        Assert.That(tokenResponse.StatusCode, Is.EqualTo(HttpStatusCode.OK), body);
        string token = JsonDocument.Parse(body).RootElement.GetProperty("access_token").GetString()!;

        Assert.That(await ItemStatusAsync(ArticleKey, "Authorization", token), Is.EqualTo(HttpStatusCode.OK));
    }
}
