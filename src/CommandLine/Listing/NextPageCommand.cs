using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine.Listing;

public class NextPageCommand(VideoContext context, ShellContext shellContext) : ICommand
{
    public IRenderable Description() => new Text("Loads the next page of videos");

    public async Task Run(string[] args)
    {
        var maxPage = Math.Max(0, (int)Math.Ceiling(shellContext.TotalCount / (double)shellContext.GridSettings.PageSize) - 1);
        var nextPage = Math.Min(shellContext.GridSettings.Page + 1, maxPage);
        shellContext.GridSettings = shellContext.GridSettings with { Page = nextPage };

        var (videos, totalCount) = await ListVideoService.ShowVideos(context, shellContext.GridSettings);
        shellContext.Videos = videos;
        shellContext.TotalCount = totalCount;
    }

    public IRenderable Syntax() => Text.Empty;
}
