using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine;

public class RecalculateCalculatedTagsCommand(Application application) : ICommand
{
    public IRenderable Description()
    {
        return new Text("Recalculates the calculated tags for all videos");
    }

    public Task Run(string[] args)
    {
        return application.RecalculateCalculatedTags(CancellationToken.None);
    }

    public IRenderable Syntax() => Text.Empty;
}