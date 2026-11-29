using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine.Listing;

public class Filter(VideoContext context, ShellContext shellContext) : ICommand
{
    public IRenderable Description() =>
        new Rows([
            new Text("Modifies the filtering/sorting"),
            ..GridSettings.ParseMap.Syntax.SyntaxDescriptions()
        ]);

    public async Task Run(string[] args)
    {
        shellContext.GridSettings = shellContext.GridSettings.Parse(args);
        
        shellContext.Videos = await ListVideoService.ShowVideos(context, shellContext.GridSettings);
    }

    public IRenderable Syntax() => GridSettings.ParseMap.Syntax.SyntaxMarkup();
}