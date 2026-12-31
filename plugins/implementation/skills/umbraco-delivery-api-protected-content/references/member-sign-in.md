# Member sign-in from a front end

Read this when members sign in to a headless front end (SPA, mobile app, Next.js) and see the
content their groups allow. The flow is OpenID Connect authorization code + PKCE, with Umbraco as the
identity provider.

## Building blocks (fetch the docs before implementing)

- **Configuration, client settings, login page, external providers, logout** —
  [Protected content in the Delivery API](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/protected-content-in-the-delivery-api.md)
- **The login form and member sign-up** —
  [Members registration and login](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/tutorials/members-registration-and-login.md)
- **Signing members in with Entra ID, Google and others** — the
  `umbraco-security-external-logins` skill

## Steps

1. **Configure.** Merge [`appsettings.MemberSignIn.json`](../assets/appsettings.MemberSignIn.json)
   into `appsettings.json`. `LoginRedirectUrls` lists every front-end callback URL, per environment,
   absolute and exact: no wildcards, no relative paths. A relative or missing URL makes Umbraco log a
   warning and remove the `umbraco-member` client, so every sign-in fails. `LogoutRedirectUrls` is
   only needed if the front end signs members out of Umbraco. For testing in Swagger, add
   `https://{umbraco-host}/umbraco/swagger/oauth2-redirect.html` to `LoginRedirectUrls`.
2. **Give members a login page.** Copy
   [`MemberLoginPathComposer.cs`](../assets/MemberLoginPathComposer.cs) and set `<MemberLoginPath>`;
   without it Umbraco sends members to `/Account/Login`. Create a content node at that path whose
   template renders the docs' `Login.cshtml`: it posts to `UmbLoginController` with `RedirectUrl`
   taken from the `ReturnUrl` query string, which is what returns the member to the sign-in flow.
   To offer an external provider as well, the client adds `identity_provider=UmbracoMembers.<SchemeName>`
   to the authorize request.
3. **Restart, and rebuild `DeliveryApiContentIndex`** if this change switches member authorization
   on, as [access-rules.md](access-rules.md#switching-member-authorization-on-or-off) explains.
4. **Configure the client.** Most OpenID Connect libraries need only the authority (the Umbraco
   site; discovery is at `/.well-known/openid-configuration`) and these values:

   | Setting | Value |
   |---|---|
   | `client_id` | `umbraco-member` (no client secret) |
   | `response_type` | `code` |
   | PKCE | required, `S256` |
   | `redirect_uri` | exactly one of `LoginRedirectUrls` |
   | `scope` | empty, `openid` and/or `offline_access` (refresh tokens need `offline_access`) |

   The docs advise against public clients in web apps. When the front end has a server (Next.js,
   ASP.NET Core), run the flow and keep the tokens there, and have the browser talk to that server.
5. **Sign out**, if needed: `POST /umbraco/delivery/api/v1/security/member/revoke` with
   `client_id=umbraco-member&token=...` revokes a token; redirecting the browser to
   `/umbraco/delivery/api/v1/security/member/signout?post_logout_redirect_uri=...` (one of
   `LogoutRedirectUrls`) ends the member's Umbraco session too.
6. **Verify.** Open the authorize URL (`/umbraco/delivery/api/v1/security/member/authorize` with the
   settings above) in a browser: it shows the login page, then returns to the callback with a
   `code`. Then make the requests in [access-rules.md](access-rules.md#what-each-request-returns).

Two-factor authentication isn't available in this flow; enforce it at an external identity provider.

## Done

Tell the user:
- the redirect URLs configured, per environment, and the login page path;
- the client settings from step 4, and where the tokens are kept;
- that the index was rebuilt, or must be after deploying;
- which of the requests in step 6 were made and what they returned, or that none were.
