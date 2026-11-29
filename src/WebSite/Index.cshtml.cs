using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

namespace VideoGallery.Website;

internal sealed class HomeModel : PageModel
{
    public IActionResult OnGet()
    {
        return RedirectToPage("/VideoGrid/Index");
    }
}