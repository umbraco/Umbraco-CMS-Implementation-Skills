# Access rules for protected content

Read this with either flow's reference.

## Building blocks (fetch the docs before implementing)

- **Member authorization and tokens** —
  [Protected content in the Delivery API](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/headless-and-apis/content-delivery-api/protected-content-in-the-delivery-api.md)
- **Members and member groups** —
  [Members](https://docs.umbraco.com/umbraco-cms/17.latest/manage-and-publish-content/users-and-members/members.md)

## Switching member authorization on or off

1. Change `DeliveryApi:MemberAuthorization` and **restart**: Umbraco registers the sign-in clients
   at startup.
2. **Rebuild `DeliveryApiContentIndex`** (Settings > Examine Management) after every switch, on or
   off. The index changes shape with the setting:
   - **Switched on, not rebuilt:** every query (`/content?...`) returns no items for everyone,
     because queries now require a protection flag the old entries don't have. Items by id or path
     still work, which makes this look like a querying bug.
   - **Switched off, not rebuilt:** protected items stay in the index and queries stop filtering
     them, so anonymous queries list protected content (item requests still answer 401).

## Sending the token

`Authorization: Bearer {access_token}` on every request. Any other header name is ignored and the
request is anonymous.

Tokens last a quarter of `Umbraco:CMS:Global:TimeOut`: **five minutes** with the default 20-minute
`TimeOut`. Refresh tokens last the full `TimeOut`. Read `expires_in` instead of assuming a lifetime,
and don't raise `TimeOut` to stretch tokens: it is also the backoffice idle timeout.

Umbraco revokes a member's tokens when its member groups change, or it is locked out, unapproved or
deleted. The next request with that token answers 401; get a new token and retry once.

The sign-in endpoints answer `400` with "This server only accepts HTTPS requests" over plain http
while `Umbraco:CMS:Global:UseHttps` is `true` (the default). Run the site on https locally rather
than turning `UseHttps` off.

## What each request returns

Content paths below are under `/umbraco/delivery/api/v2`; the sign-in endpoints stay on v1
(`/umbraco/delivery/api/v1/security/member/...`).

| Request | No token | Token, member allowed | Token, member not allowed |
|---|---|---|---|
| `/content/item/{id}` or `{path}` of a protected item | 401 | 200 | 403 |
| `/content/items?id=...` with any protected item | 401 for the whole request | 200 | 403 |
| `/content?fetch=...&filter=...` | protected items left out | included | left out, no error |

Unprotected content answers the same with or without a token.

With `DeliveryApi:PublicAccess` set to `false`, every request also needs the `Api-Key` header; a
member token doesn't replace it. The key is a server-side secret, so a browser front end can't
combine the two: put a server in between.

## Docs corrections (Umbraco 17.5.3)

| Docs snippet | Problem | Use instead |
|---|---|---|
| `Authentication: Bearer {access token}` | Umbraco reads the `Authorization` header; this request is anonymous and protected items answer 401 | `Authorization: Bearer {access token}` |
| "Access tokens expire after one hour" | They last `Global:TimeOut` / 4, five minutes by default | Read `expires_in`; refresh with `offline_access` or a new token |
| "When enabling or disabling member authentication, the `DeliveryApiContentIndex` must be rebuilt", with no reason | See [Switching member authorization on or off](#switching-member-authorization-on-or-off) | Rebuild on every switch |

## Symptoms

| Symptom | Cause |
|---|---|
| Every query is empty after turning member authorization on | `DeliveryApiContentIndex` not rebuilt |
| Protected items appear in anonymous queries | Member authorization was turned off without a rebuild |
| 401 with a token | The header isn't `Authorization`; the token expired (five minutes by default) or was revoked; member authorization isn't on for this site |
| 403 with a token | The member isn't in a group the item's Public access allows |
| 401 for a list of ids | One of them is protected; request it separately |
| 400 "only accepts HTTPS requests" from `/security/member/...` | Plain http with `Global:UseHttps` true |
