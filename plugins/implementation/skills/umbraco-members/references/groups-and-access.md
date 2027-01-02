# Groups and member-only access

## When to use this

Use this for member groups, Public Access restrictions, automatic group assignment and member-only
server endpoints on a Razor website. Headless protected content belongs to
`umbraco-delivery-api-protected-content`; broad threat review belongs to `umbraco-security`.

## Building blocks

Fetch [Members](https://docs.umbraco.com/umbraco-cms/17.latest/manage-and-publish-content/users-and-members/members.md),
the member-only pages section of the
[registration and login tutorial](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/tutorials/members-registration-and-login.md),
and [IMemberManager](https://docs.umbraco.com/umbraco-cms/17.latest/develop-with-umbraco/templating-and-rendering/querying/imembermanager.md).
The tutorial's automatic group assignment sample is intentionally broad; do not copy it without a
project policy.

## Implementation sequence

1. Establish the access model first: which member types exist, which groups are ordinary or
   privileged, whether new accounts are approved automatically, and which pages/endpoints require
   which group. Approval and group membership are separate decisions.
2. In the backoffice, create groups and configure group-based Public Access on the protected content.
   Choose the login page and a dedicated no-access page. Confirm inherited protection for descendants
   in the actual site rather than assuming navigation structure is access control.
3. Hiding a menu item is not protection. Test the protected page by direct URL as an anonymous
   visitor, a member in the required group and a member in another group. A correct login flow should
   return the member to the originally requested local page where the built-in flow supports it.
4. Automatic assignment must be server-controlled and scoped. Add only the explicit default group
   (for example Readers) for the intended member type/registration path. Never let a posted group
   name choose privileged access. A paid, administrator or otherwise privileged group needs a
   separate approval/payment/admin process.
5. Make save handlers idempotent and preserve existing groups. Check current roles before assigning;
   do not replace the member's role collection, remove manual memberships, save repeatedly in a loop,
   or assign on every unrelated member save. Registration through the built-in controller has a
   creation-detection trap: the identity store suppresses the initial saved notification and the
   controller saves the member again for custom properties, so the remaining `MemberSavedNotification`
   can be an update-shaped notification. In the maintainer-verified pattern from
   [umbraco/Umbraco-CMS#18207](https://github.com/umbraco/Umbraco-CMS/pull/18207), use
   `member.CreateDate == member.UpdateDate` to distinguish creation in that notification; do not
   assume `WasPropertyDirty("Id")` still works there. Recheck this against the installed CMS version
   and use a custom registration path when exact creation semantics are business-critical. Test
   initial registration, repeated saves and edits to existing members.
6. For custom endpoints, use the authenticated current member (`IMemberManager.GetCurrentMemberAsync`,
   `IsMemberAuthorizedAsync`, or an appropriate member authorization attribute) rather than a member
   ID/email/group supplied by the client. Authorize every state-changing or personal-data endpoint,
   not only page views. With `[UmbracoMemberAuthorize]`, the constructor order is allow type, allow
   group, allow members; in 17.5.3 there are no settable `AllowType`/`AllowGroup` properties, so do
   not put a group in the first argument or invent named property syntax.
7. Public Access protects routed content pages. On a site that also exposes the Delivery API, the
   same protection hides the node there; member tokens and headless redirect/index concerns belong
   to `umbraco-delivery-api-protected-content`. It does not make `/media/` or `wwwroot` files
   private: those requests can bypass the content pipeline. Member-specific endpoint responses also
   need an explicit cache decision: use no-store/private cache headers (for example
   `[ResponseCache(NoStore = true, Location = ResponseCacheLocation.None)]` where appropriate) or
   explain the equivalent protection. Route protected-file delivery and wider shared-cache design to
   `umbraco-security` before claiming end-to-end privacy.
8. Build the project and, in an approved disposable site, verify direct URLs and endpoint responses
   for anonymous, correct-group and wrong-group members. Include repeated-save and manually-assigned
   group checks. Do not describe a code review as a live access-control test.

## Done

State the protected content and groups, login/no-access pages, automatic assignment rule, endpoint
authorization rule, media/cache limitations and exact positive/negative checks performed. Manual
backoffice steps are acceptable when tools cannot perform them, but must be identified as manual.