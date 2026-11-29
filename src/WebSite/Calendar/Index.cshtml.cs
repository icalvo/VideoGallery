using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using VideoGallery.Library;

namespace VideoGallery.Website.Calendar;

public sealed class CalendarModel(Application application) : PageModel
{
    public CalendarDay[][]? Weeks { get; private set; }
    public YearlyStat[]? YearlyStats { get; private set; }

    public async Task OnGet(CancellationToken ct)
    {
        var startDate = await application.FirstEvent(ct) ?? new DateOnly(DateTime.Today.Year, 1, 1);
        startDate = new DateOnly(startDate.Year, startDate.Month, 1);
        var daysSinceMonday = ((int)startDate.DayOfWeek - (int)DayOfWeek.Monday + 7) % 7;
        startDate = startDate.AddDays(-daysSinceMonday);
        YearlyStats = await application.GetYearlyStats(ct);
        var vidsPerDate = (await application.GetVideosPerDate(startDate, ct))
            .SelectMany(v => v.Watches.Select(w => new {w, v}))
            .WithoutNullsStr(x => x.w.Date, (x, d) => (x.w, x.v, d))
            .GroupBy(
                x => x.d, 
                x => new CalendarEvent(application.VideoEventTitle(x.v), application.VideoEventTooltip(x.v), x.v.Id, x.w.Description))
            .ToDictionary(x => x.Key, x => x.ToList());
        var comments = await application.GetWatchDayComments(ct);
        var commentsPerDate = comments.ToDictionary(x => x.Date, x => x.Comment);

        var noVidEvents = await application.GetNoVideoEvents(ct);
        foreach (var noVideoEvent in noVidEvents)
        {
            if (!vidsPerDate.ContainsKey(noVideoEvent.Date))
                vidsPerDate[noVideoEvent.Date] = [];
            vidsPerDate[noVideoEvent.Date].Add(new CalendarEvent("NO VID", ""));
        }

        Weeks = [.. Enumerate(startDate, DateOnly.FromDateTime(DateTime.Today))
            .Chunk(7)
            .Select(week => week
                .Select(d => new CalendarDay([.. vidsPerDate.GetValueOrDefault(d) ?? []], d, commentsPerDate.GetValueOrDefault(d))).ToArray())];
        return;
    }
    
    public async Task<IActionResult> OnPostUpdateWatchDayComment(DateOnly date, string? comment, CancellationToken ct)
    {
        try
        {
            await application.SetWatchDayComment(date, comment, ct);
            return new JsonResult(new { success = true });
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, error = ex.Message });
        }
    }

    public async Task<IActionResult> OnPostUpdateWatchDescription(Guid videoId, DateOnly date, string? description, CancellationToken ct)
    {
        try
        {
            await application.UpdateWatchDescription(videoId, date, description, ct);
            return new JsonResult(new { success = true });
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, error = ex.Message });
        }
    }

    public async Task<IActionResult> OnPostCreateNoVideoEvent(DateOnly date, CancellationToken ct)
    {
        try
        {
            await application.AddNoVideoEvent(date, ct);
            return new JsonResult(new { success = true });
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, error = ex.Message });
        }
    }

    public async Task<IActionResult> OnPostDeleteNoVideoEvent(DateOnly date, CancellationToken ct)
    {
        try
        {
            await application.RemoveNoVideoEvent(date, ct);
            return new JsonResult(new { success = true });
        }
        catch (Exception ex)
        {
            return new JsonResult(new { success = false, error = ex.Message });
        }
    }

    private static IEnumerable<DateOnly> Enumerate(DateOnly d1, DateOnly d2)
    {
        while (d1 <= d2)
        {
            yield return d1;
            d1 = d1.AddDays(1);
        }
    }
}