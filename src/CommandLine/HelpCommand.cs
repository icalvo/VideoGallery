using System.Globalization;
using Spectre.Console;
using Spectre.Console.Rendering;

namespace VideoGallery.CommandLine;

public class HelpCommand : ICommand
{
    public Verb[] Verbs { get; }
    public HelpCommand(IEnumerable<Verb> availableVerbs)
    {
        Verb selfVerb = new("help", () => this);
        Verbs = [ ..availableVerbs, selfVerb ];
    }

    public IRenderable Description()
    {
        return new Text("Show help");
    }

    public Task Run(string[] args)
    {
        var verbName = args.ElementAtOrDefault(0);

        if (verbName == null)
        {
            foreach (var verb in Verbs)
            {
                AnsiConsole.MarkupInterpolated(CultureInfo.InvariantCulture, $"[green]{verb.Name}[/]: ");
                AnsiConsole.Write(verb.BuildCommand().Description());
                AnsiConsole.WriteLine();
            }
        }
        else
        {
            var cmd = new ExecuteVerbCommand(Verbs.Where(v => v.Name != "help"));
            var matchingVerb = cmd.MatchingVerb(verbName);
            var matchingCmd = matchingVerb.BuildCommand();
            AnsiConsole.MarkupInterpolated(CultureInfo.InvariantCulture, $"[green]{matchingVerb.Name}[/] ");
            AnsiConsole.Write(matchingCmd.Syntax());
            AnsiConsole.WriteLine();
            AnsiConsole.Write(matchingCmd.DetailedHelp());
            AnsiConsole.WriteLine();
        }

        return Task.CompletedTask;
    }

    public IRenderable Syntax() => Text.Empty;
}