# Response caching

Response caching controls HTTP caching behavior for browsers, proxies and CDNs. It does not stop the
server executing Razor or API logic for requests that reach it.

## Contents

- [Choose the correct layer](#choose-the-correct-layer)
- [Static files and ImageSharp](#static-files-and-imagesharp)
- [ResponseCache on rendering](#responsecache-on-rendering)

## Building blocks (fetch the docs before implementing)

- **Umbraco response-cache examples**: [Response Caching](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/caching/response-caching.md)
- **Microsoft response caching concepts**: [Response caching in ASP.NET Core](https://learn.microsoft.com/en-us/aspnet/core/performance/caching/response)

## Choose the correct layer

Use response caching when the client/proxy should reuse a response. Use server output caching when
the server should reuse a rendered result. They can complement one another:

- server output cache reduces origin work;
- browser/proxy cache reduces repeat network requests;
- a CDN or external frontend cache has its own invalidation contract and is outside Umbraco's output
  cache.

## Static files and ImageSharp

For static front-end assets, use long-lived `Cache-Control` only with cache-busting/versioned file
names or another deployment versioning strategy. Exclude Umbraco backoffice assets and never apply
public long-lived caching to private or user-specific responses.

The docs show an `IConfigureOptions<StaticFileOptions>` implementation that sets headers by file
extension and skips the backoffice path. Keep that boundary intact rather than globally caching every
file.

ImageSharp browser caching is configured separately through the documented imaging cache setting.
Do not confuse browser max-age with server processing or media published-cache behavior.

## ResponseCache on rendering

`[ResponseCache]` can emit HTTP cache policy headers for a custom rendering endpoint, but it is not
the server-side output cache. A correct answer to "the Razor code still runs every request" normally
needs [website-output.md](website-output.md), possibly together with response headers.

Be careful with authenticated/member pages, anti-forgery forms and `Set-Cookie` responses. These
must not become publicly cacheable. If a page renders `@Html.AntiForgeryToken()` or otherwise sets
`no-store`, do not fight that signal without understanding the security impact.

## Done

Tell the user whether you changed server output reuse, HTTP cache headers, or both; which clients or
proxies may store the response; and how private/backoffice responses are excluded.
