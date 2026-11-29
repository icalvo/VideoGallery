using Icm;
using Icm.Commands;

namespace VideoGallery.CommandLine;

public class CustomPrompt
{
    private readonly InteractivePrompt _ip;
    private readonly BasicStatus _basicStatus;
    private readonly AutocompleteStatus _completionStatus;

    public CustomPrompt()
    {
        _basicStatus = new BasicStatus();
        _completionStatus = new AutocompleteStatus();
        var h = new HistoryStatus();
        KeyMap[] keyMaps = [
            ..BasicStatus.DefaultKeyMap(_basicStatus),
            ..HistoryStatus.DefaultKeyMap(_basicStatus, h),
            ..AutocompleteStatus.DefaultKeyMap(_completionStatus, _basicStatus)
        ];
        _ip = new InteractivePrompt(keyMaps);
    }

    public string Prompt(string prompt, string[] completions)
    {
        _basicStatus.Prompt = $"{prompt}> ";
        _completionStatus.Completions = completions;
        var subCommand = _ip.Run();
        return subCommand;
    }
}
