using System.Reflection;
using Examine;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Configuration.Models;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Security;
using Umbraco.Cms.Infrastructure.Examine;
using Umbraco.Cms.Web.Common.Security;

namespace Umbraco.Skills.Examples.DeliveryApiProtectedContent;

// VALIDATION-ONLY harness: NOT generated from the skill's assets/ and NOT part of what the skill
// ships to users.
//
// The skill tells users to put the two appsettings files' sections into appsettings.json. The
// reference instance is shared by every skill example, so the projected files (embedded in this
// assembly) are bound into DeliveryApiSettings here instead. That is the same configuration users
// copy, so the gate tests the files the skill ships.
public class ExampleHostWiringComposer : IComposer
{
    /// <summary>A second API member that is NOT in the group the protected item allows.</summary>
    public const string OutsiderClientId = "skills-example-outsider";
    public const string OutsiderClientSecret = "skills-example-outsider-secret-not-a-real-one";
    public const string OutsiderUserName = "skills-example-api-outsider";

    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.PostConfigure<DeliveryApiSettings>(settings =>
        {
            foreach (string file in new[] { "appsettings.MemberSignIn.json", "appsettings.ServerToServer.json" })
            {
                using Stream stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(file)
                    ?? throw new InvalidOperationException($"{file} was not embedded.");
                IConfigurationRoot configuration = new ConfigurationBuilder().AddJsonStream(stream).Build();
                IConfigurationSection section = configuration.GetSection("Umbraco:CMS:DeliveryApi:MemberAuthorization");
                settings.MemberAuthorization ??= new DeliveryApiSettings.MemberAuthorizationSettings();
                section.Bind(settings.MemberAuthorization, options => options.ErrorOnUnknownConfiguration = true);
            }

            DeliveryApiSettings.ClientCredentialsFlowSettings flow = settings.MemberAuthorization!.ClientCredentialsFlow!;
            flow.AssociatedMembers = flow.AssociatedMembers.Append(new DeliveryApiSettings.ClientCredentialsFlowMemberSettings
            {
                ClientId = OutsiderClientId,
                ClientSecret = OutsiderClientSecret,
                UserName = OutsiderUserName,
            }).ToArray();
        });

        builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, RebuildIndexWithoutProtectionFields>();
    }
}

/// <summary>
/// Turning member authorization on changes what DeliveryApiContentIndex holds (a protected flag and
/// the members and groups allowed per item), and every anonymous query then requires protected:n.
/// An index built before that has no such field, so every query returns nothing until it is rebuilt:
/// the step the skill tells users to take. The test database and its index survive between runs, so
/// the harness takes that step when the index predates member authorization. Validation-only.
/// </summary>
public class RebuildIndexWithoutProtectionFields(IExamineManager examineManager, IIndexRebuilder indexRebuilder)
    : INotificationAsyncHandler<UmbracoApplicationStartedNotification>
{
    public async Task HandleAsync(UmbracoApplicationStartedNotification notification, CancellationToken cancellationToken)
    {
        if (!examineManager.TryGetIndex(Constants.UmbracoIndexes.DeliveryApiContentIndexName, out IIndex? index))
        {
            return;
        }

        long total = index.Searcher.CreateQuery().All().Execute().TotalItemCount;
        long flagged = index.Searcher.CreateQuery().NativeQuery("protected:(y OR n)").Execute().TotalItemCount;
        if (total > 0 && flagged == 0)
        {
            await indexRebuilder.RebuildIndexAsync(Constants.UmbracoIndexes.DeliveryApiContentIndexName, TimeSpan.Zero, true);
        }
    }
}

/// <summary>
/// Signs a member in with the member cookie, standing in for the login page that posts to
/// UmbLoginController (that page needs a content node, a template and an antiforgery token), so a test
/// can drive the authorization code flow from the authorize endpoint onwards. Validation-only.
/// </summary>
[ApiExplorerSettings(IgnoreApi = true)]
public class ExampleMemberSignInController(IMemberManager memberManager, IMemberSignInManager signInManager) : Controller
{
    [HttpPost]
    [Route("example/protected-content/sign-in")]
    public async Task<IActionResult> SignIn([FromQuery] string userName)
    {
        MemberIdentityUser? member = await memberManager.FindByNameAsync(userName);
        if (member is null)
        {
            return NotFound();
        }

        await signInManager.SignInAsync(member, isPersistent: false);
        return NoContent();
    }
}
