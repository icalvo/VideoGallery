using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VideoGallery.Interfaces;
using VideoGallery.Library;
using VideoGallery.Library.Parsing;

namespace VideoGallery.Website.VideoGrid;

internal sealed class VideoGridModel(Application application) : PageModel
{
    [BindProperty(SupportsGet = true)] public string? Search { get; set; }

    [BindProperty(SupportsGet = true)] public SortingType SortType { get; set; }

    [BindProperty(SupportsGet = true)] public string? SortField { get; set; } = nameof(VideoExtensions.LastViewDate);

    public VideoDto[] Videos { get; private set; } = [];
    public int TotalVideosCount { get; private set; }

    public string[] AllTags { get; private set; } = [];

    [BindProperty]
    public string? ReturnUrl { get; set; }
    
    [BindProperty(SupportsGet = true)]
    public string? ErrorMessage { get; set; }

    public IEnumerable<CustomQuery> CustomQueries { get; set; } = [];

    public HashSet<string> ReferencedQueryNames { get; set; } = [];

    public async Task<IActionResult> OnGet(CancellationToken ct)
    {
        var standardQuery = await application.GetStandardQuery(ct);
        var qs = Request.QueryString;
        if (!qs.HasValue)
        {
            return RedirectToPage(standardQuery);
        }
        
        var q = new QuerySpec (Search ?? "", SortType, SortField);

        CustomQueries = await application.GetCustomQueries(ct);
        ReferencedQueryNames = QueryReferences.GetAllReferencedNames(CustomQueries.Select(cq => cq.Spec.Search));
        AllTags = await application.GetAllTagNames(ct);
        Videos = await application.GetVideos(q, ct);
        TotalVideosCount = await application.GetVideosCount(ct);
        return Page();
    }

    public async Task<IActionResult> OnPostEditVideoNumSequences(Guid videoId, int numsequences, CancellationToken ct)
    {
        await application.SetNumSequences(videoId, numsequences, ct);
        return RedirectToReturnUrl();
    }
    
    public async Task<IActionResult> OnPostWatchVideo(Guid videoId, DateOnly newDate, CancellationToken ct)
    {
        await application.WatchVideo(videoId, newDate, ct);
        return RedirectToReturnUrl();
    }

    public async Task<IActionResult> OnPostUnwatchVideo(Guid videoId, CancellationToken ct)
    {
        await application.UnwatchVideo(videoId, ct);
        return RedirectToReturnUrl();
    }

    public async Task<IActionResult> OnPostDeleteVideo(Guid videoId, CancellationToken ct)
    {
        await application.DeleteVideo(videoId, ct);
        return RedirectToReturnUrl();
    }

    public async Task<IActionResult> OnPostDeleteVideoTag(Guid videoId, Guid tagId, CancellationToken ct)
    {
        return RedirectToReturnUrl(await application.DeleteTagsFromVideo(videoId, tagId, ct));
    }

    public async Task<IActionResult> OnPostAddVideoTags(Guid videoId, string tags, CancellationToken ct)
    {
        var tagNames = tags.Split(',', StringSplitOptions.RemoveEmptyEntries|StringSplitOptions.TrimEntries);
        return RedirectToReturnUrl(await application.AddTagsToVideo(videoId, tagNames, ct));
    }

    public async Task<IActionResult> OnPostSaveQuery(string queryName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(queryName))
            return RedirectToReturnUrl("Query name is required");
        var querySpec = new QuerySpec(Search ?? "", SortType, SortField);
        await application.UpsertCustomQuery(queryName, querySpec, ct);
        return RedirectToPage("./Index", querySpec);
    }

    public async Task<IActionResult> OnPostRenameQuery(string queryName, string newQueryName, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(queryName) || string.IsNullOrWhiteSpace(newQueryName))
            return RedirectToReturnUrl("Query name and new name are required");
        var error = await application.RenameCustomQuery(queryName, newQueryName, ct);
        return RedirectToReturnUrl(error);
    }
    
    public async Task<IActionResult> OnPostDeleteQuery(string queryName, CancellationToken ct)
    {
        var error = await application.DeleteCustomQuery(queryName, ct);
        return RedirectToReturnUrl(error);
    }
    
    private RedirectResult RedirectToReturnUrl(string? error = null) => 
        Redirect(
            string.IsNullOrEmpty(ReturnUrl)
            ? ""
            : ReplaceError(ReturnUrl, error));

    public static string ReplaceError(string url, string? error)
    {
        return url.ModifyQueryString(newQueryString =>
            {
                newQueryString.Remove(nameof(ErrorMessage));
                if (error is not null)
                    newQueryString.Add(nameof(ErrorMessage), error);
            });
    }
}