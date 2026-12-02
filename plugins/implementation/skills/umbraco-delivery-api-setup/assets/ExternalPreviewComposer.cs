using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;

namespace <Namespace>;

public sealed class ExternalPreviewComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.Services.Configure<ExternalPreviewSettings>(
            builder.Config.GetSection(ExternalPreviewSettings.SectionName));
        builder.AddUrlProvider<ExternalPreviewUrlProvider>();
    }
}
