# Password recovery

## When to use this

Use this when a website member forgets a local-account password. Do not use backoffice-user reset
documentation as a substitute, and do not build recovery for an external-only member who must use
that provider's account recovery.

## Verified contract

Fetch [IMemberManager](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/imembermanager.md)
and, when external sign-in exists,
[Lightweight External Members](https://docs.umbraco.com/umbraco-cms/17.latest/run-in-production/security/lightweight-external-members.md)
before implementing. `IMemberManager` inherits the member user-manager contract. For Umbraco 17.5.3 it exposes:

- `FindByEmailAsync(string email)`
- `GeneratePasswordResetTokenAsync(MemberIdentityUser user)`
- `ResetPasswordAsync(MemberIdentityUser user, string token, string newPassword)`
- `VerifyUserTokenAsync(user, tokenProvider, purpose, token)` through the inherited contract

The concrete member manager rejects reset-token generation and password reset for external-only
members. Check these members and explain the provider-owned path rather than throwing an unhandled
exception. `IsExternalOnly` identifies lightweight members backed only by the external-member table;
it does not mean every content-based member that can also sign in through an external provider. For
those members, decide from `HasPasswordAsync` and the site's identity policy whether local recovery
is appropriate, and do not silently create a local password where the external provider owns account
recovery. Confirm the same contract against the installed CMS version before implementing.

## Implementation sequence

1. Discover the existing sign-in page, layout, mail abstraction, password policy, member approval
   policy, external-login use and configured Identity/token options. Do not read protected settings
   or request credentials in chat. If delivery is not configured, provide the boundary and manual
   configuration checklist rather than inventing SMTP values.
2. Add a request form posting with antiforgery. On POST, normalize input through the Identity
   lookup (`FindByEmailAsync`) and always return the same public acknowledgement whether the account
   exists, is missing, is unsuitable or mail delivery fails after the token is generated. Do not
   enumerate accounts. Log operational detail without tokens, passwords or personal data.
3. For a suitable local member, generate the token with `GeneratePasswordResetTokenAsync`. Encode it
   for URL transport with ASP.NET Core's base64-url encoder/decoder or an equivalent reversible
   encoding; do not concatenate the raw token into a link or use a lossy hash as the token.
4. Build an absolute reset link on a trusted site origin and route it to the reset action. Keep the
   member identity lookup server-side (normally email in the link plus hidden form fields), never a
   client-selected account ID. Use the site's existing mail abstraction and a non-sending test double
   in evaluation. Do not send real email.
5. Add a reset form with antiforgery, password confirmation and normal validation. On POST, find the
   member again, decode the token exactly once, and call `ResetPasswordAsync`. Treat invalid,
   malformed, expired or already-used tokens as failure without revealing which part failed. Do not
   mark success because a link merely has a token-shaped string.
6. Token lifetime comes from the configured ASP.NET Core Identity token provider and any project
   overrides. Do not borrow a stated lifetime from backoffice-user documentation or hard-code it in
   the UI. Where executable verification is permitted, test a deliberately invalid token and the
   configured expiry behavior; otherwise state it as unchecked.
7. After success, invalidate the browser flow appropriately and send the member to sign in. Do not
   automatically sign in unless that is explicitly desired and consistent with approval/security
   policy. Keep return URLs local and do not reflect reset tokens into markup, logs or validation
   messages.
8. Build the project. In an approved disposable site, test unknown email, valid local member,
   external-only member, malformed token, reused token, expired token where configurable, weak
   password mismatch and successful sign-in with the new password. Distinguish implemented behavior
   from checks not run.

## Done

Name the request/reset endpoints or views, token encoding, mail boundary, neutral-response behavior,
expiry source and validation evidence. Any custom production implementation copied beyond a tiny
illustrative snippet must itself be compiled or runtime-gated; prose is not proof.