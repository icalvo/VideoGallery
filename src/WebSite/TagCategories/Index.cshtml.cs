using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VideoGallery.Library;

namespace VideoGallery.Website.TagCategories;

internal sealed class TagCategoriesModel(Application application) : PageModel
{
    public TagCategoryDetail[] Categories { get; set; } = [];

    public async Task OnGet(CancellationToken ct)
    {
        Categories = await application.GetCategoryDetails(ct);
    }

    public async Task<IActionResult> OnPostCreateCategory(
        char categoryId, string categoryName, string foregroundColor, string backgroundColor, CancellationToken ct)
    {
        await application.CreateCategory(categoryId, categoryName, foregroundColor, backgroundColor, ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostUpdateCategory(
        char categoryId, string categoryName, string foregroundColor, string backgroundColor, CancellationToken ct)
    {
        await application.UpdateCategory(categoryId, categoryName, foregroundColor, backgroundColor, ct);
        return RedirectToPage();
    }

    public async Task<IActionResult> OnPostDeleteCategory(char categoryId, CancellationToken ct)
    {
        await application.DeleteCategory(categoryId, ct);
        return RedirectToPage();
    }

    /// <summary>
    /// Converts a stored CSS color to a #rrggbb value usable by &lt;input type="color"&gt;.
    /// </summary>
    public static string ToHexColor(string cssName)
    {
        if (cssName is { Length: 7 } && cssName[0] == '#')
            return cssName;

        return cssName.ToUpperInvariant() switch
        {
            "WHITE" => "#ffffff",
            "BLACK" => "#000000",
            "RED" => "#ff0000",
            "GREEN" => "#008000",
            "BLUE" => "#0000ff",
            "YELLOW" => "#ffff00",
            _ => "#000000",
        };
    }
}
