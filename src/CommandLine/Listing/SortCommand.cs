using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine.Listing;

public class SortCommand(VideoContext context, ShellContext shellContext) : ICommand
{
    public IRenderable Description() =>
        new Text("Sets the sorting (same fields and behavior as the website) and reloads the list. Without arguments, clears sorting.");

    public async Task Run(string[] args)
    {
        shellContext.GridSettings = shellContext.GridSettings.ParseSort(args);

        var (videos, totalCount) = await ListVideoService.ShowVideos(context, shellContext.GridSettings);
        shellContext.Videos = videos;
        shellContext.TotalCount = totalCount;
    }

    public IRenderable Syntax() => new Text("[name|duration|comments|seqs|date] [asc|desc]");
}
