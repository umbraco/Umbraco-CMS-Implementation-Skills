using Umbraco.Extensions;

namespace Umbraco.Cms.Web.Common.PublishedModels;

// Our additions to the generated BlogPost model.
public partial class BlogPost
{
    // Shown under the title: the free-text date if there is one, else the publish date.
    public string DisplayDate => !string.IsNullOrWhiteSpace(TextDate)
        ? TextDate
        : PublishDate.ToString("d MMMM yyyy");

    private HomePage? _homePage;

    // Used by the layout for the logo link and the footer.
    public HomePage? HomePage
    {
        get
        {
            if (_homePage is null)
            {
                _homePage = this.AncestorOrSelf<HomePage>();
            }

            return _homePage;
        }
    }

    // "More posts" panel at the foot of each post.
    public IEnumerable<BlogPost> RelatedPosts => this.Parent()!
        .Children<BlogPost>()
        .Where(x => x.Id != Id)
        .Take(3);
}
