# Server-to-server access

Read this when a server, scheduled job or back end reads protected content with no person signing in.
It signs in as an **API member**: an ordinary member that Umbraco also accepts client credentials for.

## Building blocks (fetch the docs before implementing)

- **API members and the token request** —
  [Server to server access](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/protected-content-in-the-delivery-api/server-to-server-access.md)

## Steps

1. **Create the member** in the Members section, approved, and add it to the member groups whose
   content the caller may read.
2. **Configure.** Merge [`appsettings.ServerToServer.json`](../assets/appsettings.ServerToServer.json)
   into `appsettings.json`, with `UserName` set to that member's username, and delete the
   `ClientSecret` line from the merged file: set it in an environment variable or secret store as
   `Umbraco__CMS__DeliveryApi__MemberAuthorization__ClientCredentialsFlow__AssociatedMembers__0__ClientSecret`.
   Restart; the backoffice then lists the member as an API member.
3. **Rebuild `DeliveryApiContentIndex`** if this change switches member authorization on, as
   [access-rules.md](access-rules.md#switching-member-authorization-on-or-off) explains.
4. **Call it.** Copy [`DeliveryApiMemberClient.cs`](../assets/DeliveryApiMemberClient.cs) into the
   calling application (not the Umbraco site), register it with
   `AddUmbracoDeliveryApiMemberClient(configuration.GetSection("..."))` and send requests through the
   `DeliveryApiMemberClient.HttpClientName` client. It requests the token, reuses it until shortly
   before `expires_in`, and fetches a new one once when Umbraco answers 401. Without the asset, the
   token request is:

   ```http
   POST /umbraco/delivery/api/v1/security/member/token
   Content-Type: application/x-www-form-urlencoded

   grant_type=client_credentials&client_id=umbraco-member-<ClientId>&client_secret=<ClientSecret>
   ```

   **`client_id` is `umbraco-member-` followed by the configured `ClientId`.** Umbraco registers the
   client under that name, and the configured name alone is refused.
5. **Verify** with the requests in [access-rules.md](access-rules.md#what-each-request-returns),
   using this member's token.

## Docs corrections (Umbraco 17.5.3)

| Docs snippet | Problem | Use instead |
|---|---|---|
| Configures `"ClientId": "my-client"`, then requests the token as `umbraco-member-my-client` without saying why | Readers send `my-client` and get `invalid_client` | `client_id=umbraco-member-<ClientId>`; the asset adds the prefix |
| `ApiAccessTokenService`: `new HttpClient()` for each token, `.GetAwaiter().GetResult()` inside a lock, the `IdentityModel` package | Blocks a thread on every renewal, creates a socket per token, and keeps a revoked token until it expires | `DeliveryApiMemberClient.cs`: `IHttpClientFactory`, an async lock, plain form post, a retry on 401 |

## Done

Tell the user:
- the API member's username and groups, and where the client secret is stored;
- the `client_id` to request the token with (`umbraco-member-<ClientId>`);
- where the client code went and how it was registered;
- which requests were made and what they returned, or that none were.
