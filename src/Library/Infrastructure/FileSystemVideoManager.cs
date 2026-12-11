using System.Globalization;
using CliWrap;
using CliWrap.Buffered;
using VideoGallery.Interfaces;

namespace VideoGallery.Library.Infrastructure;

public class FileSystemVideoManager(string videosFolder) : IVideoManager
{
    public Task Delete(string video, CancellationToken ct = default)
    {
        var path = Path.Combine(videosFolder, video);
        if (File.Exists(path))
            File.Delete(path);
        return Task.CompletedTask;
    }

    public Task Upload(string filePath, CancellationToken ct = default)
    {
        var fileName = Path.GetFileName(filePath);
        var destination = Path.Combine(videosFolder, $"{fileName}");
        File.Move($"{filePath}", destination);
        Console.WriteLine($"Moved to {destination}");
        return Task.CompletedTask;
    }

    public async Task Upload(Stream content, string fileName, CancellationToken ct = default)
    {
        var destination = Path.Combine(videosFolder, fileName);
        await using var file = File.Create(destination);
        await content.CopyToAsync(file, ct);
        Console.WriteLine($"Saved to {destination}");
    }

    public Task<bool> Exists(string video, CancellationToken ct = default)
    {
        return Task.FromResult(File.Exists(Path.Combine(videosFolder, video)));
    }

    public async Task<TimeSpan> GetDuration(string video, CancellationToken ct = default)
    {
        var filePath = Path.Combine(videosFolder, $"{video}");
        var cmd = Cli.Wrap("ffprobe").WithArguments(args =>
            args.Add("-v").Add("error").Add("-show_entries").Add("format=duration").Add("-sexagesimal").Add("-of")
                .Add("default=noprint_wrappers=1:nokey=1").Add(filePath));
        var result = await cmd.ExecuteBufferedAsync(ct);
        var t = TimeSpan.Parse(result.StandardOutput.Trim(), CultureInfo.InvariantCulture);
        return t;
    }

    public Task<string> GetVideoSharedLink(string video, CancellationToken ct = default)
    {
        return Task.FromResult(Path.Combine(videosFolder, video));
    }

    public Task<string> GetVideoStreamLink(string video, CancellationToken ct = default) =>
        GetVideoSharedLink(video, ct);

    public Task<Stream> GetThumbnail(string video, CancellationToken ct = default)
    {
        throw new NotSupportedException("Not supported on file system");
    }
}
