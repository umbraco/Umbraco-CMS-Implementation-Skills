# Registration, login and logout

## When to use this

Use this when visitors need to join or sign in to the public website. For editor/backoffice
accounts, stop and use user/security guidance instead. For SSO, 2FA or headless sign-in, route to
the sibling skills named in `SKILL.md`.

## Building blocks

Fetch the full
[Member registration and login tutorial](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/tutorials/members-registration-and-login.md)
and [IMemberManager](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/imembermanager.md)
before implementing. Use the tutorial's built-in snippets as a starting point, but adapt them to
the existing site.

The tutorial's starter kit, `_Master.cshtml`, generated `Login` content model, Content Base and
Navigation Base compositions, and CSS are sample context. They are not prerequisites. Do not
install a starter kit or create those types merely to satisfy copied markup.

## Implementation sequence

1. Discover the existing layout, templates, member type alias, username/email policy, approval
   policy, existing account pages and project styling. If there is no member type, use the normal
   Members section flow; do not confuse Member Types with backoffice user groups.
2. Create or adapt Login, Register Member and Login Status partials from the installed-version
   snippets. Render them from a suitable template or existing account page; a partial that is never
   rendered is not a working flow.
3. Preserve the snippet mechanics rather than re-implementing them:
   - build the models with `MemberModelBuilderFactory` where the snippet does;
   - post through `Html.BeginUmbracoForm` to `UmbLoginController.HandleLogin`,
     `UmbRegisterController.HandleRegisterMember` or
     `UmbLoginStatusController.HandleLogout`;
   - keep the documented model prefixes (`loginModel`, `registerModel`, `logoutModel`) and the
     encrypted route values created by `BeginUmbracoForm`;
   - keep validation summary/tag helpers and antiforgery protection.
4. Configure member type, redirect and automatic sign-in deliberately. The built-in register
   controller signs the member in only when `AutomaticLogIn` is true. Do not use automatic sign-in
   to bypass a project policy requiring approval or moderation. Credential validation, account
   creation and having an authenticated session are different checks.
5. Redirects are not input to trust blindly. The built-in controllers accept only local redirect
   URLs and otherwise use the current/root page. Keep that behavior; do not append an unchecked
   `returnUrl` to account links or hand it directly to `Redirect`.
6. Use `IMemberManager` for current-member state and authorization checks. Do not use legacy
   `Members` helpers, backoffice user managers, or an ID/email supplied by the browser as proof of
   identity.
7. Build the project. Where an approved disposable site is available, verify anonymous rendering,
   registration validation errors, successful sign-in, logout, local redirect behavior and a
   non-approved account according to the site's policy. Never claim those flows from a compile-only
   check.

## Source-checked behavior to preserve

The v17 built-in controllers are POST-only surface actions with antiforgery and Umbraco form-route
validation. Registration creates a `MemberIdentityUser`, saves supported custom properties, and
uses local redirects. Login calls the member sign-in manager, handles lockout/not-allowed/two-factor
outcomes, and redirects to the requested current URL after Public Access login. Logout signs out the
current member. Recheck the installed version before relying on details; do not present this skill's
summary as your own fresh source check.

## Done

Name the member type, pages/templates and partials changed, approval/automatic-sign-in behavior,
redirect rules and validation performed. Explicitly separate compile evidence from browser/account
checks. Leave mail delivery, external login, 2FA and headless tokens to their owning flows.