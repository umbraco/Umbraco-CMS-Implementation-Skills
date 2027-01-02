---
name: umbraco-members
description: >
  Build website member accounts in Umbraco 17+: visitor registration, sign-in/sign-out,
  forgotten-password recovery, member groups and member-only pages or endpoints. Use this
  whenever someone says "people can create an account", "visitors need to sign in to my
  website", "members can't reset a forgotten password", "only members should see this page",
  "new members need a group", "hidden pages are still public", or asks whether members are
  backoffice editors. Covers Razor-site member flows built on Umbraco's member Identity
  services. SKIP: backoffice users and editor accounts, external login/SSO
  (umbraco-security-external-logins), two-factor authentication (umbraco-security-2fa),
  headless member tokens or Delivery API protected content
  (umbraco-delivery-api-protected-content), generic Razor mechanics (umbraco-templating),
  broad hardening (umbraco-security), non-Umbraco projects and Umbraco below 17.
---

# Members

Members are website visitors, not backoffice users. Use Umbraco's member Identity services and
built-in surface-controller forms where they fit; do not create editor accounts or invent a
parallel password system.

| Task | Open |
|---|---|
| Visitors join, sign in, sign out or see their account state | [registration-and-login.md](references/registration-and-login.md) |
| Forgotten-password request, reset link and new-password form | [password-recovery.md](references/password-recovery.md) |
| Groups, Public Access, member-only pages/endpoints, automatic group assignment | [groups-and-access.md](references/groups-and-access.md) |
| External provider sign-in | sibling skill `umbraco-security-external-logins` |
| Authenticator-app second factor | sibling skill `umbraco-security-2fa` |
| Headless sign-in or protected Delivery API content | sibling skill `umbraco-delivery-api-protected-content` |

**Before writing code, open the task's reference and fetch its official documentation.** The
references distinguish verified member APIs from starter-kit sample context and cover reset-token,
approval, group-preservation and direct-URL traps. This skill ships no implementation assets.

## How to decide

Start with the site's existing member type, layout, login page and access rules. Prefer the
installed-version Login, Register Member and Login Status snippets for ordinary Razor-site forms.
Write custom code only for gaps the built-ins do not cover, such as password recovery or a
project-specific group policy. Ask before changing approval, email uniqueness, password rules,
member type aliases, or privileged group membership.

## Version compatibility

Target Umbraco 17+. Read the resolved CMS version from project package metadata before choosing
examples. The `17.latest` documentation can describe a later minor than the installed CMS; check
APIs against the installed version. Do not copy backoffice-user recovery, external-login or 2FA
guidance into a basic member-account flow.

## Best practices

- Keep member creation, sign-in and group assignment server-controlled. Never trust a posted
  member ID, group name or return URL.
- Preserve moderation and approval policy. Registration, credential validation and an
  authenticated session are separate outcomes.
- Use antiforgery-protected POSTs for account changes and validate local redirects.
- Treat Public Access as page protection, not protection for `/media/` or `wwwroot` files, and do
  not place personalized member responses in a shared public cache.
- Test negative cases: unknown email, unapproved member, bad/expired reset link, anonymous direct
  URL, wrong group, repeated member saves and client-supplied IDs.

## Validation

All paths are **Documented**: no implementation code, `assets/`, or `examples/` projects are
shipped, and no runtime gate covers them. Use [`evals/evals.json`](evals/evals.json) with
`umbraco-skill-evaluator`; [evals/README.md](evals/README.md) describes fixtures and grading.
Report only builds, source/document checks and browser/runtime checks actually performed.