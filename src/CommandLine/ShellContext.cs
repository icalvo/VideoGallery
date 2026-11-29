using VideoGallery.CommandLine.Listing;
using VideoGallery.Library;

namespace VideoGallery.CommandLine;

public class ShellContext(GridSettings gridSettings, Video[] videos)
{
    private readonly CustomPrompt _ip = new();

    public GridSettings GridSettings { get; set; } = gridSettings;

    public Video[] Videos { get; set; } = videos;

    public string Prompt(string[] completions) => _ip.Prompt(GridSettings.ToString(), completions);

    public Guid? SelectedVideo(int idx) =>
        Videos.ElementAtOrDefault(idx)?.Id;

    public override string ToString()
    {
        return $"{GridSettings}";
    }
}
