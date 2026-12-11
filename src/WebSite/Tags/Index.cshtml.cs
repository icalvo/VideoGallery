using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using Microsoft.EntityFrameworkCore.Metadata.Internal;
using VideoGallery.Library;

namespace VideoGallery.Website.Tags;

internal sealed class TagsModel(Application application) : PageModel
{
    public TagCategory[] Categories { get; set; } = [];
    public TagDetail[] TagDetails { get; set; } = [];

    public async Task OnGet(CancellationToken ct)
    {
        Categories = await application.GetCategories(ct);
        TagDetails = await application.GetTags(ct);
    }

    public async Task<IActionResult> OnPostDeleteTag(Guid tagId, CancellationToken ct)
    {
        await application.DeleteTag(tagId, ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteCategory(char categoryId, CancellationToken ct)
    {
        await application.DeleteCategory(categoryId, ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateCategory(
        char categoryId, string categoryName, string foregroundColor, string backgroundColor, CancellationToken ct)
    {
        await application.CreateCategory(categoryId, categoryName, foregroundColor, backgroundColor, ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostCreateTag(char categoryId, string tagName, CancellationToken ct)
    {
        await application.CreateTag(categoryId, tagName, ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostRenameTag(Guid tagId, string newTagText, CancellationToken ct)
    {
        await application.RenameTag(tagId, newTagText, ct);
        return RedirectToPage();
    }
}