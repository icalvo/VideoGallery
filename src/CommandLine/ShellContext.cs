using VideoGallery.CommandLine.Listing;
using VideoGallery.Library;

namespace VideoGallery.CommandLine;

public class ShellContext(GridSettings gridSettings, Video[] videos, int totalCount)
{
    private readonly CustomPrompt _ip = new();

    public GridSettings GridSettings { get; set; } = gridSettings;

    public Video[] Videos { get; set; } = videos;

    public int TotalCount { get; set; } = totalCount;

    public int PageOffset => GridSettings.Page * GridSettings.PageSize;

    public string Prompt(string[] completions) => _ip.Prompt(GridSettings.ToString(), completions);

    public Guid? SelectedVideo(int idx)
    {
        var localIndex = idx - PageOffset;
        return localIndex >= 0 ? Videos.ElementAtOrDefault(localIndex)?.Id : null;
    }

    public override string ToString()
    {
        return $"{GridSettings}";
    }
}
