using System.Globalization;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using VideoGallery.Library;
using VideoGallery.Library.Parsing;

namespace VideoGallery.CommandLine.Listing;

public static class ListVideoService
{
    public static async Task<(Video[] Videos, int TotalCount)> ShowVideos(VideoContext context, GridSettings settings)
    {
        var namedQueries = await context.Queries.ToDictionaryAsync(cq => cq.Label, cq => cq.Spec.Search);
        var query = QueryBuilder.BuildQuery(
            context.Videos.Include(v => v.Tags).Include(v => v.Watches),
            context.CustomQueryExpressions,
            VideoContext.AddSorting,
            new QuerySpec(settings.Query, settings.SortType, settings.SortField),
            namedQueries);

        var totalCount = await query.CountAsync();
        var offset = settings.Page * settings.PageSize;
        var videos = await query.Skip(offset).Take(settings.PageSize).ToArrayAsync();
        var grid = new Grid();

        if (settings.PrintIndexes) grid.AddColumn();
        grid.AddColumn(new GridColumn { Width = 80 });
        grid.AddColumns(3);

        grid.AddRow([
            ..settings.PrintIndexes ? new[] { new Text("") } : [],
            new Text("File", new Style(Color.Red, Color.Black)).LeftJustified(),
            new Text("Duration", new Style(Color.Red, Color.Black)).LeftJustified(),
            new Text("Actors", new Style(Color.Red, Color.Black)).LeftJustified(),
        ]);
        var i = offset;
        foreach (var video in videos)
        {
            grid.AddRow([
                ..settings.PrintIndexes ? new[] { new Text(i.ToString(CultureInfo.InvariantCulture)) } : [],
                new Text(video.Filename) { Overflow = Overflow.Ellipsis },
                new Text(video.Duration.ToString("hh':'mm':'ss", CultureInfo.InvariantCulture)),
                new Text(video.Tags.FirstOrDefault(t => t.TagCategoryId == 'a')?.Name ?? string.Empty),
            ]);
            i++;
        }

        AnsiConsole.Write(grid);

        var totalPages = Math.Max(1, (int)Math.Ceiling(totalCount / (double)settings.PageSize));
        AnsiConsole.MarkupLine($"[grey]Page {settings.Page + 1} of {totalPages} ({totalCount} videos)[/]");

        return (videos, totalCount);
    }
}
