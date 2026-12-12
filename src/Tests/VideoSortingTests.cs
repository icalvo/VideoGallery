using VideoGallery.Interfaces;
using VideoGallery.Library;
using VideoGallery.Library.Parsing;

namespace VideoGallery.Tests;

public class VideoSortingTests
{
    private static Video MakeVideo(string filename, TimeSpan duration, int seqs, string? comments, params DateOnly?[] watchDates)
    {
        var video = new Video(Guid.NewGuid(), filename, duration, seqs, comments);
        foreach (var date in watchDates)
        {
            video.Watch(date);
        }

        return video;
    }

    [Fact]
    public void LastViewDateAscendingOrdersUnwatchedThenUnknownThenOldestToNewest()
    {
        var newer = MakeVideo("newer.mp4", TimeSpan.FromMinutes(5), 1, null, new DateOnly(2026, 6, 1));
        var older = MakeVideo("older.mp4", TimeSpan.FromMinutes(5), 1, null, new DateOnly(2025, 1, 15));
        var unknown = MakeVideo("unknown.mp4", TimeSpan.FromMinutes(5), 1, null, [null]);
        var unwatched = MakeVideo("unwatched.mp4", TimeSpan.FromMinutes(5), 1, null);

        var source = new[] { newer, older, unknown, unwatched }.AsQueryable();
        var spec = new QuerySpec("", SortingType.Ascending, nameof(VideoExtensions.LastViewDate));

        var result = VideoContext.AddSorting(source, spec).Select(v => v.Filename).ToArray();

        Assert.Equal(["unwatched.mp4", "unknown.mp4", "older.mp4", "newer.mp4"], result);
    }

    [Fact]
    public void LastViewDateDescendingOrdersNewestToOldestThenUnknownThenUnwatched()
    {
        var newer = MakeVideo("newer.mp4", TimeSpan.FromMinutes(5), 1, null, new DateOnly(2026, 6, 1));
        var older = MakeVideo("older.mp4", TimeSpan.FromMinutes(5), 1, null, new DateOnly(2025, 1, 15));
        var unknown = MakeVideo("unknown.mp4", TimeSpan.FromMinutes(5), 1, null, [null]);
        var unwatched = MakeVideo("unwatched.mp4", TimeSpan.FromMinutes(5), 1, null);

        var source = new[] { unwatched, unknown, older, newer }.AsQueryable();
        var spec = new QuerySpec("", SortingType.Descending, nameof(VideoExtensions.LastViewDate));

        var result = VideoContext.AddSorting(source, spec).Select(v => v.Filename).ToArray();

        Assert.Equal(["newer.mp4", "older.mp4", "unknown.mp4", "unwatched.mp4"], result);
    }

    [Fact]
    public void SortsByFilenameAndDuration()
    {
        var b = MakeVideo("b.mp4", TimeSpan.FromMinutes(10), 2, "z");
        var a = MakeVideo("a.mp4", TimeSpan.FromMinutes(3), 1, "a");
        var source = new[] { b, a }.AsQueryable();

        var byName = VideoContext.AddSorting(source, new QuerySpec("", SortingType.Ascending, nameof(Video.Filename)))
            .Select(v => v.Filename)
            .ToArray();
        var byDurationDesc = VideoContext.AddSorting(source, new QuerySpec("", SortingType.Descending, nameof(Video.Duration)))
            .Select(v => v.Filename)
            .ToArray();

        Assert.Equal(["a.mp4", "b.mp4"], byName);
        Assert.Equal(["b.mp4", "a.mp4"], byDurationDesc);
    }

    [Fact]
    public void LastViewDateNonePreservesOriginalOrder()
    {
        var b = MakeVideo("b.mp4", TimeSpan.FromMinutes(10), 2, "z");
        var a = MakeVideo("a.mp4", TimeSpan.FromMinutes(3), 1, "a");
        var source = new[] { b, a }.AsQueryable();

        var result = VideoContext.AddSorting(source, new QuerySpec("", SortingType.None, nameof(VideoExtensions.LastViewDate)))
            .Select(v => v.Filename)
            .ToArray();

        Assert.Equal(["b.mp4", "a.mp4"], result);
    }

    [Fact]
    public void LastViewDateExtensionReturnsLatestNonNullDate()
    {
        var unwatched = MakeVideo("u.mp4", TimeSpan.FromMinutes(1), 1, null);
        var unknown = MakeVideo("w.mp4", TimeSpan.FromMinutes(1), 1, null, [null]);
        var mixed = MakeVideo("m.mp4", TimeSpan.FromMinutes(1), 1, null, null, new DateOnly(2024, 5, 1), new DateOnly(2025, 8, 20));

        Assert.Null(unwatched.LastViewDate());
        Assert.Null(unknown.LastViewDate());
        Assert.Equal(new DateOnly(2025, 8, 20), mixed.LastViewDate());
    }
}
