using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine;

public class RegisterNoVideoEventCommand(VideoContext context) : ICommand
{
    public IRenderable Description()
    {
        return new Text("Registers an event without a watched video");
    }

    public async Task Run(string[] args)
    {
        var date = AnsiConsole.Prompt(
            new SelectionPrompt<DateOnly>()
                .Title("When did the no video event happen?"));

        context.NoVideoEvents.Add(new NoVideoEvent(date));
        await context.SaveChangesAsync();
    }

    public IRenderable Syntax() => new Text("date");
}