using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine.Listing;

public class PrevPageCommand(VideoContext context, ShellContext shellContext) : ICommand
{
    public IRenderable Description() => new Text("Loads the previous page of videos");

    public async Task Run(string[] args)
    {
        var prevPage = Math.Max(0, shellContext.GridSettings.Page - 1);
        shellContext.GridSettings = shellContext.GridSettings with { Page = prevPage };

        var (videos, totalCount) = await ListVideoService.ShowVideos(context, shellContext.GridSettings);
        shellContext.Videos = videos;
        shellContext.TotalCount = totalCount;
    }

    public IRenderable Syntax() => Text.Empty;
}
