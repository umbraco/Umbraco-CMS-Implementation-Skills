---
name: umbraco-delivery-api-protected-content
description: >
  Serve member-protected Umbraco 17+ content through the Content Delivery API: member sign-in from a
  headless front end (authorization code + PKCE) and server-to-server access as an API member (client
  credentials). Use this whenever the user wants protected or members-only content in a headless,
  SPA, Next.js or mobile front end, asks about MemberAuthorization, AuthorizationCodeFlow,
  ClientCredentialsFlow, API members or the /security/member/authorize and /token endpoints, or when
  protected content answers 401 or 403, a member token is refused, queries go empty after enabling
  member authorization, or a token expires sooner than expected. SKIP: enabling or querying the API
  for public content (umbraco-delivery-api-setup); custom endpoints (umbraco-delivery-api-extending);
  member login on a Razor site; non-Umbraco projects and Umbraco below 17.
---

# Delivery API protected content

Protected content (Public access on a content node) is hidden from the Delivery API until member
authorization is turned on. Then a member's access token unlocks what the member's groups allow.
Pick the row for who signs in.

| Who signs in | Reference | Start from |
|---|---|---|
| A member, in a front end (SPA, mobile app, Next.js): authorization code + PKCE | [member-sign-in.md](references/member-sign-in.md) | [`appsettings.MemberSignIn.json`](assets/appsettings.MemberSignIn.json), [`MemberLoginPathComposer.cs`](assets/MemberLoginPathComposer.cs) |
| A server, job or back end, as an API member: client credentials | [server-to-server.md](references/server-to-server.md) | [`appsettings.ServerToServer.json`](assets/appsettings.ServerToServer.json), [`DeliveryApiMemberClient.cs`](assets/DeliveryApiMemberClient.cs) |

**Before writing any code or configuration, open the reference for your row and
[access-rules.md](references/access-rules.md), and start from the assets.** The Umbraco docs get
several details wrong or leave them unexplained; the references' Docs corrections tables hold the
fixes. When you pass a correction on, say it comes from this skill.

## Version compatibility

Targets **Umbraco 17+**.

## Best practices

- **Protect by member group, not by member,** so access changes in the backoffice, not in config.
- **Keep tokens and secrets out of the browser where you can.** Client secrets and the `Api-Key`
  belong on a server.

## Validation

Objective assertions live in [`evals/evals.json`](evals/evals.json); run them with
`umbraco-skill-evaluator`. Coverage tier: **Asserted** by the `dotnet test` gate on the Clean host
(`examples/protected-content/`), which loads both appsettings files and runs both flows.
