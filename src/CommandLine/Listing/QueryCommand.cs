using Spectre.Console;
using Spectre.Console.Rendering;
using VideoGallery.Library;

namespace VideoGallery.CommandLine.Listing;

public class QueryCommand(VideoContext context, ShellContext shellContext) : ICommand
{
    public IRenderable Description() =>
        new Text("Sets the list query using website syntax and reloads the list. Without arguments, reloads the current list.");

    public IRenderable DetailedHelp()
    {
        var atomsTable = new Table().Border(TableBorder.Rounded);
        atomsTable.AddColumn("[bold]Pattern[/]");
        atomsTable.AddColumn("[bold]Meaning[/]");
        atomsTable.AddColumn("[bold]Example[/]");
        atomsTable.AddRow("plain text", "Filename contains the text (case-insensitive)", "[green]vacation[/]");
        atomsTable.AddRow("[cyan]\"...\"[/]", "Plain text with spaces (escape quotes with \\\")", "[green]\"my video\"[/]");
        atomsTable.AddRow("contains [cyan]:[/]", "Exact tag name", "[green]x:pending[/]");
        atomsTable.AddRow("ends with [cyan]:[/]", "Any tag whose name starts with that prefix", "[green]q:[/]");
        atomsTable.AddRow("[cyan]lastview:unknown[/]", "Has watches, but every watch date is null", "[green]lastview:unknown[/]");
        atomsTable.AddRow("[cyan]lastview:Nm[/] / [cyan]Ny[/]", "Latest watch date within the last N months or years", "[green]lastview:3m[/], [green]lastview:1y[/]");
        atomsTable.AddRow("[cyan]mindur:[/] / [cyan]maxdur:[/]", "Duration at least / at most (m or m:ss)", "[green]mindur:5[/], [green]maxdur:10:30[/]");
        atomsTable.AddRow("[cyan]catrep:c,Nm[/] / [cyan]Ny[/]", "Tag in category c also on a video watched in last N m/y", "[green]catrep:a,6m[/], [green]catrep:a,1y[/]");
        atomsTable.AddRow("[cyan]`Name`[/]", "Insert a saved query by name (can nest)", "[green]`P` and C[/]");

        return new Rows(
            Description(),
            Text.Empty,
            new Rule("[bold yellow]Query syntax[/]").LeftJustified(),
            new Markup("Combine conditions with [cyan]and[/], [cyan]or[/], [cyan]implies[/], and [cyan]not[/] (case-insensitive)."),
            Text.Empty,
            new Markup("[bold]Operators and grouping[/]"),
            new Markup("  [cyan]and[/]       both sides must match (binds tighter than [cyan]or[/])"),
            new Markup("  [cyan]or[/]        either side may match"),
            new Markup("  [cyan]implies[/]   if A then B (equivalent to [cyan]not A or B[/]); weakest, right-associative"),
            new Markup("  [cyan]not[/]       negates the next expression (right-associative)"),
            new Markup("  [cyan]( ... )[/]   group subexpressions"),
            new Markup("  [grey]Precedence (weakest -> strongest): implies, or, and, not[/]"),
            Text.Empty,
            new Markup("[bold]Atoms[/]"),
            atomsTable,
            Text.Empty,
            new Markup("[bold]Examples[/]"),
            new Markup("  [green]x:pending or x:unprocessed[/]"),
            new Markup("  [green]not x:pending and not lastview:unknown[/]"),
            new Markup("  [green](x:pending or not lastview:1y) and not q:[/]"),
            new Markup("  [green]`MyFilter` and not x:pending[/]"));
    }

    public async Task Run(string[] args)
    {
        if (args.Length > 0)
        {
            shellContext.GridSettings = shellContext.GridSettings with
            {
                Query = string.Join(' ', args),
                Page = 0,
            };
        }

        var (videos, totalCount) = await ListVideoService.ShowVideos(context, shellContext.GridSettings);
        shellContext.Videos = videos;
        shellContext.TotalCount = totalCount;
    }

    public IRenderable Syntax() => new Text("[query]");
}
