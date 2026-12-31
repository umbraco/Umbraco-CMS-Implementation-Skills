using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.ViewEngines;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Web.Common.Controllers;
using Umbraco.Cms.Web.Common.PublishedModels;
using Umbraco.Extensions;

namespace Contoso.Web.Controllers;

// Route hijack for the "blogList" document type.
public class BlogListController : RenderController
{
    public BlogListController(
        ILogger<BlogListController> logger,
        ICompositeViewEngine compositeViewEngine,
        IUmbracoContextAccessor umbracoContextAccessor)
        : base(logger, compositeViewEngine, umbracoContextAccessor)
    {
    }

    public override IActionResult Index()
    {
        // error CS0246: The type or namespace name 'BlogPost' could not be found
        IEnumerable<BlogPost> posts = CurrentPage!.Children<BlogPost>()
            .OrderByDescending(x => x.PublishDate);

        ViewData["Posts"] = posts.ToList();
        return CurrentTemplate(CurrentPage);
    }
}
