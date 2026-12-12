using System.Diagnostics;
using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Interfaces;
using VideoGallery.Library;
using VideoGallery.Library.Infrastructure;

namespace VideoGallery.CommandLine;

public class OpenVideoCommand(VideoContext context, ShellContext shellContext, Options options) : ICommand
{
    public IRenderable Description()
    {
        return new Text("Opens a video with the default viewer");
    }

    public async Task Run(string[] args)
    {
        var videoIndexArg = args.ElementAtOrDefault(0);
        if (videoIndexArg == null || !int.TryParse(videoIndexArg, out var videoIndex))
        {
            throw new CommandArgumentException("Need an video number");
        }

        var video = await context.Videos.FindAsync(shellContext.SelectedVideo(videoIndex))
                    ?? throw new Exception("Video not found");

        IVideoManager videoManager = VideoManagerFactory.Create(options);
        var fileToOpen = await videoManager.GetVideoSharedLink(video.Filename);
        ProcessStartInfo psi = new ProcessStartInfo
        {
            FileName = fileToOpen,
            UseShellExecute = true,
            WindowStyle = ProcessWindowStyle.Normal
        };
        Process.Start(psi);
    }

    public IRenderable Syntax() => new Text("video_number");
}