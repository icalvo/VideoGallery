using System.Reflection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using VideoGallery.CommandLine;
using VideoGallery.CommandLine.Listing;
using VideoGallery.Interfaces;
using VideoGallery.Library;
using VideoGallery.Library.DefaultPlugin;

var config = BuildConfiguration();

var mainCommand = BuildMainCommand();
await mainCommand.Run(args);
return;

IConfiguration BuildConfiguration() =>
    new ConfigurationBuilder()
        .AddEnvironmentVariables()
        .AddUserSecrets(
            Assembly.GetEntryAssembly()
            ?? throw new InvalidOperationException("No entry assembly."))
        .Build();
ICommand BuildMainCommand()
{
    var cnxstr = config["ConnectionStrings:Db"] ?? throw new Exception("No connection string");
    var options = new Options(
        config["Storage:Folder"] ?? throw new Exception("Storage:Folder must be defined"), 
        config["Storage:Type"] ?? throw new Exception("Storage:Type must be defined"));
    var pluginOptions = new PluginOptions
    {
        Path = config["Plugin:Path"],
        Assembly = config["Plugin:Assembly"],
    };
    var pluginType = PluginLocator.TryFindPluginType(pluginOptions);
    ITagValidation tagValidation =
        pluginType == null ? new DefaultTagValidation() :
        (ITagValidation)(Activator.CreateInstance(pluginType) ?? throw new Exception($"Failed to create plugin {pluginType.FullName}"));
    var dbFactory = new SimpleDbContextFactory(cnxstr);
    var application = new Application(NullLogger<Application>.Instance, dbFactory, tagValidation, VideoManagerFactory.Create(options));
    Verb[] generalVerbs =
    [
        new("add", () => new AddVideoCommand(options, application)),
        new("register", () => new RegisterVideoCommand(options, application)),
        new("init", () => new InitDatabaseCommand(BuildContext())),
        new("calctags", () => new RecalculateCalculatedTagsCommand(application)),
        new("calendar", () => new CalendarCommand(BuildContext())),
        new("novideo", () => new RegisterNoVideoEventCommand(BuildContext())),
    ];

    if (args.Length == 0)
    {
        Console.WriteLine("Cnxstr: " + cnxstr);
        Console.WriteLine("Options: " + options);
        Console.WriteLine("Plugin: " + (pluginType?.FullName ?? "Default"));
        return new ShellCommand(BuildContext(), ShellVerbs, generalVerbs);
    }

    return new ExecuteVerbCommand(generalVerbs);

    Verb[] ShellVerbs(ShellContext sc) =>
    [
        new("query", () => new QueryCommand(BuildContext(), sc)),
        new("sort", () => new SortCommand(BuildContext(), sc)),
        new("next", () => new NextPageCommand(BuildContext(), sc)),
        new("prev", () => new PrevPageCommand(BuildContext(), sc)),
        new("details", () => new ShowDetailsCommand(BuildContext(), sc)),
        new("open", () => new OpenVideoCommand(BuildContext(), sc, options)),
        new("update", () => new UpdateVideoCommand(BuildContext(), sc)),
        new("watch", () => new WatchVideoCommand(BuildContext(), sc)),
        new("unwatch", () => new UnwatchVideoCommand(BuildContext(), sc)),
        new("exit", () => new ExitCommand())
    ];

    VideoContext BuildContext() => dbFactory.CreateDbContext();
}
