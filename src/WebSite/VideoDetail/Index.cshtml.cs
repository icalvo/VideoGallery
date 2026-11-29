using System.Globalization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VideoGallery.Interfaces;
using VideoGallery.Library;

namespace VideoGallery.Website.VideoDetail;

internal sealed class VideoDetailModel(IVideoManager manager, Application application) : PageModel
{
    public Guid Id { get; set; }
    [BindProperty]
    public string? Filename { get; private set; }
    [BindProperty]
    public string? Duration { get; private set; }
    [BindProperty]
    public int NumSequences { get; set; }
    [BindProperty]
    public string? Comments { get; set; }
    [BindProperty]
    public DateOnly? LastViewDate { get; private set; }
    public ICollection<DateOnly?> Watches { get; set; } = [];
    public TagDto[] Tags { get; set; } = [];

    [BindProperty]
    public string? PreviewLink { get; private set; }
    public string[] Categories { get; private set; } = [];
    public string[] AllTags { get; private set; } = [];
    public async Task OnGet(Guid id, CancellationToken ct)
    {
        var video = await application.GetVideoById(id, ct) ?? throw new Exception("Video not found");
        await PopulateVideoDetails(video, ct);
    }

    private async Task PopulateVideoDetails(VideoDto video, CancellationToken ct)
    {
        PreviewLink = await manager.GetVideoSharedLink(video.Filename, ct);
        Id = video.Id;
        Filename = video.Filename;
        Duration = video.Duration < TimeSpan.FromHours(1)
            ? video.Duration.ToString(@"m\:ss", CultureInfo.InvariantCulture)
            : video.Duration.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture);
        NumSequences = video.NumSequences;
        Comments = video.Comments;
        LastViewDate = video.LastViewDate();
        Watches = [.. video.Watches.Select(w => w.Date)];
        Tags = [.. video.Tags];
        AllTags = await application.GetAllTagNames(ct);
    }

    public async Task<IActionResult> OnPostEditVideo(Guid id, CancellationToken ct)
    {
        var existing = await application.GetVideoById(id, ct);
        await application.UpdateVideo(
            id, 
            Duration == null ? null : TimeSpan.ParseExact(Duration, [@"m\:ss", @"h\:mm\:ss"], CultureInfo.InvariantCulture), 
            NumSequences, 
            // Duration form does not post Comments; keep existing value
            Comments ?? existing.Comments, ct);
        return RedirectToPage("Index", new { Id = id });
    }

    public async Task<IActionResult> OnPostEditVideo2(Guid id, CancellationToken ct)
    {
        var existing = await application.GetVideoById(id, ct);
        await application.UpdateVideo(id, existing.Duration, existing.NumSequences, Comments, ct);
        return RedirectToPage("Index", new { Id = id });
    }

    public async Task<IActionResult> OnPostWatchVideo(Guid videoId, DateOnly watchDate, CancellationToken ct)
    {
        await application.WatchVideo(videoId, watchDate, ct);
        return RedirectToPage("Index", new { Id = videoId });
    }

    public async Task<IActionResult> OnPostDeleteWatch(Guid videoId, DateOnly watchDate, CancellationToken ct)
    {
        await application.DeleteWatch(videoId, watchDate, ct);
        return RedirectToPage("Index", new { Id = videoId });
    }

    public async Task<IActionResult> OnPostDeleteVideo(Guid videoId, CancellationToken ct)
    {
        await application.DeleteVideo(videoId, ct);
        return RedirectToPage("/");
    }

    public async Task<IActionResult> OnPostDeleteVideoTag(Guid videoId, Guid tagId, CancellationToken ct)
    {
        await application.DeleteTagsFromVideo(videoId, tagId, ct);
        return RedirectToPage("Index", new { Id = videoId });
    }

    public async Task<IActionResult> OnPostAddVideoTags(Guid videoId, string tags, CancellationToken ct)
    {
        await application.AddTagsToVideo(videoId, tags.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries), ct);
        return RedirectToPage("Index", new { Id = videoId });
    }
    private async Task<string> GetVideoSharedLink(string video, CancellationToken ct)
    {
        var link = await manager.GetVideoSharedLink(video, ct);
        return link.Replace("dl=0", "raw=1", StringComparison.Ordinal);
    }
}