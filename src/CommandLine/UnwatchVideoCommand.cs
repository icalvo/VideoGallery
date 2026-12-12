using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine;

public class UnwatchVideoCommand(VideoContext context, ShellContext shellContext) : ICommand
{
    public IRenderable Description()
    {
        return new Text("Marks a video as watched in a specific date");
    }

    public async Task Run(string[] args)
    {
        var videoIndexArg = args.ElementAtOrDefault(0);
        if (videoIndexArg == null || !int.TryParse(videoIndexArg, out var videoIndex))
        {
            throw new CommandArgumentException("Need an video number");
        }
        
        var chosenVideo =
            await context.Videos.FindAsync(shellContext.SelectedVideo(videoIndex))
            ?? throw new Exception("Video not found");

        chosenVideo.Unwatch();
        await context.SaveChangesAsync();
    }

    public IRenderable Syntax() => new Text("video_number");
}