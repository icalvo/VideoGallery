using Microsoft.Extensions.DependencyInjection.Extensions;
using VideoGallery.Interfaces;
using VideoGallery.Library.DefaultPlugin;
using VideoGallery.Website.Auth;
using VideoGallery.Website.Startup;
using VideoGallery.Website.VideoGrid;

var app = await BuildTools.BuildApp(args);
MiscStartup.ConfigurePipeline(app);
AuthStartup.ConfigurePipeline(app);
AuthStartup.MapEndpoints(app);
Startup.MapEndpoints(app);
MiscStartup.MapRazor(app);

await app.RunAsync();

namespace VideoGallery.Website.Startup
{
    public static class BuildTools
    {
        public static Task<WebApplication> BuildApp(params string[] args)
        {
            Environment.CurrentDirectory = Path.GetDirectoryName(typeof(Program).Assembly.Location) ?? Environment.CurrentDirectory;
            var builder = WebApplication.CreateBuilder(args);
            var pluginOptions = builder.Configuration.GetSection(PluginOptions.SectionName).Get<PluginOptions>()
                                ?? new PluginOptions();
            var extensionType = PluginLocator.TryFindPluginType(pluginOptions) ?? typeof(DefaultTagValidation);
            builder.Services.TryAddScoped(typeof(ITagValidation), extensionType);

            MiscStartup.SetupBuilder(builder);
            AuthStartup.RegisterServices(builder, builder.Configuration);
            global::VideoGallery.Website.VideoGrid.Startup.RegisterServices(builder.Services, builder.Configuration); 
            global::VideoGallery.Website.Calendar.CalendarStartup.RegisterServices(builder.Services, builder.Configuration);

            var webApplication = builder.Build();
            return Task.FromResult(webApplication);
        }
    }
}