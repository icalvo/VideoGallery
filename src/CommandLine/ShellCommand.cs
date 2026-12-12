using Icm;
using Icm.Commands;
using Microsoft.EntityFrameworkCore;
using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.CommandLine.Listing;
using VideoGallery.Interfaces;
using VideoGallery.Library;
using VideoGallery.Library.Parsing;

namespace VideoGallery.CommandLine;

public class ShellCommand(
    VideoContext context,
    Func<ShellContext, Verb[]> shellVerbsBuilder,
    IEnumerable<Verb> generalVerbs) : ICommand
{
    private readonly Verb[] _generalVerbs = [.. generalVerbs];

    public IRenderable Description() => Text.Empty;

    public async Task Run(string[] args)
    {
        var shellContext = await BuildShellContext();
        var shellVerbs = shellVerbsBuilder(shellContext);
        var allVerbs = _generalVerbs.Concat(shellVerbs).ToArray();
        var cmd = new ExecuteVerbCommand(allVerbs);
        while (true)
        {
            var completions = allVerbs.Select(v => v.Name).ToArray();
            var subCommand = shellContext.Prompt(completions);
            
            if (string.IsNullOrWhiteSpace(subCommand)) return;
            
            var subargs = Tokenizer.TokenizeCommandLineToStringArray(subCommand);
            try
            {
                var executedCommand = await cmd.RunAndReturnCommand(subargs);
                if (executedCommand is ExitCommand) return;
            }
            catch (CommandArgumentException ex)
            {
                AnsiConsole.Write(new Text(ex.Message, new Style(Color.Red)));
                AnsiConsole.WriteLine();
            }
            catch (Exception ex)
            {
                AnsiConsole.WriteException(ex);
            }
        }
    }

    public IRenderable Syntax() => Text.Empty;

    private async Task<ShellContext> BuildShellContext()
    {
        var standard = (await context.Queries.SingleOrDefaultAsync(CustomQuery.DefaultQueryExpression))?.Spec;
        var settings = new GridSettings(
            standard?.Search ?? "",
            standard?.SortField ?? nameof(VideoExtensions.LastViewDate),
            standard?.SortType ?? SortingType.Ascending,
            PrintIndexes: true);
        var (videos, totalCount) = await ListVideoService.ShowVideos(context, settings);
        return new ShellContext(settings, videos, totalCount);
    }
}