using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace <Namespace>;

/// <summary>
/// Sends members who start the Delivery API sign-in (/umbraco/delivery/api/v1/security/member/authorize)
/// to the site's own login page instead of /Account/Login. The page at this path must post to
/// UmbLoginController with RedirectUrl set from the ReturnUrl query string, or the sign-in never
/// returns to the authorize endpoint.
/// </summary>
public sealed class MemberLoginPathComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
        => builder.Services.ConfigureOptions<ConfigureMemberLoginPath>();
}

public sealed class ConfigureMemberLoginPath : IConfigureNamedOptions<CookieAuthenticationOptions>
{
    // Members sign in with ASP.NET Core Identity's application cookie; the backoffice has its own scheme.
    public void Configure(string? name, CookieAuthenticationOptions options)
    {
        if (name == IdentityConstants.ApplicationScheme)
        {
            Configure(options);
        }
    }

    public void Configure(CookieAuthenticationOptions options)
        => options.LoginPath = "<MemberLoginPath>";
}
