using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine;

public class InitDatabaseCommand(VideoContext context) : ICommand
{
    public IRenderable Description()
    {
        return new Text("Initializes and migrates the DB");
    }

    public async Task Run(string[] args)
    {
        await context.Database.EnsureCreatedAsync();
    }

    public IRenderable Syntax() => Text.Empty;
}