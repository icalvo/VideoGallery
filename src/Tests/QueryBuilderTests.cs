using VideoGallery.Library;
using VideoGallery.Library.Parsing;

namespace VideoGallery.Tests;

public class QueryBuilderTests
{
    private static readonly CustomQueryExpression<Video>[] CustomExpressions =
    [
        CustomQueryExpression<Video>.Prefix("mindur:", s =>
        {
            var min = ParseDuration(s);
            return v => v.Duration >= min;
        }),
        CustomQueryExpression<Video>.Prefix("maxdur:", s =>
        {
            var max = ParseDuration(s);
            return v => v.Duration <= max;
        }),
        new(x => x == "lastview:unknown", _ => v => v.Watches.Any() && v.Watches.All(w => w.Date == null)),
        new(x => x.Length > 0 && x[^1] == ':', x => v => v.Tags.Any(t => t.Name.StartsWith(x, StringComparison.Ordinal))),
        new(x => x.Contains(':', StringComparison.Ordinal), x => v => v.Tags.Any(t => t.Name == x)),
        CustomQueryExpression<Video>.Default(text => v => v.Filename.Contains(text, StringComparison.OrdinalIgnoreCase)),
    ];

    private static TimeSpan ParseDuration(string s)
    {
        var parts = s.Split(':');
        return parts.Length == 1
            ? TimeSpan.FromMinutes(int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture))
            : new TimeSpan(0, int.Parse(parts[0], System.Globalization.CultureInfo.InvariantCulture), int.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture));
    }

    private static Video MakeVideo(string filename, int minutes, string[] tags, params DateOnly?[] watches)
    {
        var video = new Video(Guid.NewGuid(), filename, TimeSpan.FromMinutes(minutes), 1, null);
        video.AddTags([.. tags.Select(t => new Tag(t))]);

        foreach (var watch in watches)
        {
            video.Watch(watch);
        }

        return video;
    }

    [Fact]
    public void FiltersByTagsPrefixDurationAndBooleanOperators()
    {
        var v1 = MakeVideo("summer trip.mp4", 12, ["x:pending", "q:hd"]);
        var v2 = MakeVideo("winter.mp4", 4, ["a:alice"], [null]);
        var v3 = MakeVideo("spring.mp4", 8, ["a:bob"], new DateOnly(2026, 1, 1));
        var videos = new[] { v1, v2, v3 }.AsQueryable();

        var pending = QueryBuilder.BuildQuery(videos, CustomExpressions, VideoContext.AddSorting, new QuerySpec("x:pending", SortingType.None, null)).ToArray();
        Assert.Equal(["summer trip.mp4"], pending.Select(v => v.Filename));

        var prefix = QueryBuilder.BuildQuery(videos, CustomExpressions, VideoContext.AddSorting, new QuerySpec("a: and mindur:5", SortingType.None, null)).ToArray();
        Assert.Equal(["spring.mp4"], prefix.Select(v => v.Filename));

        var unknownWatch = QueryBuilder.BuildQuery(videos, CustomExpressions, VideoContext.AddSorting, new QuerySpec("lastview:unknown", SortingType.None, null)).ToArray();
        Assert.Equal(["winter.mp4"], unknownWatch.Select(v => v.Filename));

        var quoted = QueryBuilder.BuildQuery(videos, CustomExpressions, VideoContext.AddSorting, new QuerySpec("\"summer trip\"", SortingType.None, null)).ToArray();
        Assert.Equal(["summer trip.mp4"], quoted.Select(v => v.Filename));
    }

    [Fact]
    public void ExpandsSavedQueryReferences()
    {
        var v1 = MakeVideo("one.mp4", 10, ["x:pending"]);
        var v2 = MakeVideo("two.mp4", 10, ["q:hd"]);
        var videos = new[] { v1, v2 }.AsQueryable();
        var named = new Dictionary<string, string> { ["Base"] = "x:pending or q:hd" };

        var result = QueryBuilder.BuildQuery(
            videos,
            CustomExpressions,
            VideoContext.AddSorting,
            new QuerySpec("`Base` and not x:pending", SortingType.None, null),
            named).ToArray();

        Assert.Equal(["two.mp4"], result.Select(v => v.Filename));
    }
}
