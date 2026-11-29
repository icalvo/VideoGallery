using VideoGallery.Interfaces;
using VideoGallery.Library.DefaultPlugin;

namespace VideoGallery.Tests;

public class PluginLocatorTests
{
    [Fact]
    public void TryFindPluginType_with_no_options_does_not_select_library_default()
    {
        var type = PluginLocator.TryFindPluginType(new PluginOptions());
        Assert.Null(type);
    }

    [Fact]
    public void TryFindPluginType_with_explicit_path_to_library_finds_default_validation()
    {
        var libraryPath = typeof(DefaultTagValidation).Assembly.Location;
        var type = PluginLocator.TryFindPluginType(new PluginOptions { Path = libraryPath });
        AssertPluginType(type);
    }

    [Fact]
    public void TryFindPluginType_with_missing_path_throws()
    {
        Assert.Throws<FileNotFoundException>(() =>
            PluginLocator.TryFindPluginType(new PluginOptions
            {
                Path = Path.Combine(Path.GetTempPath(), Guid.NewGuid() + ".dll"),
            }));
    }

    [Fact]
    public void TryFindPluginType_with_assembly_name_loads_from_plugins_folder()
    {
        var libraryPath = typeof(DefaultTagValidation).Assembly.Location;
        var tempRoot = CreateTempDir();
        try
        {
            var pluginsDir = Path.Combine(tempRoot, "plugins");
            Directory.CreateDirectory(pluginsDir);
            File.Copy(libraryPath, Path.Combine(pluginsDir, "VideoGallery.Library.dll"));

            var type = PluginLocator.TryFindPluginType(
                new PluginOptions { Assembly = "VideoGallery.Library" },
                tempRoot);
            AssertPluginType(type);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void TryFindPluginType_with_single_plugins_dll_loads_it()
    {
        var libraryPath = typeof(DefaultTagValidation).Assembly.Location;
        var tempRoot = CreateTempDir();
        try
        {
            var pluginsDir = Path.Combine(tempRoot, "plugins");
            Directory.CreateDirectory(pluginsDir);
            File.Copy(libraryPath, Path.Combine(pluginsDir, "MyPlugin.dll"));

            var type = PluginLocator.TryFindPluginType(new PluginOptions(), tempRoot);
            AssertPluginType(type);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    [Fact]
    public void TryFindPluginType_with_multiple_plugins_requires_explicit_choice()
    {
        var libraryPath = typeof(DefaultTagValidation).Assembly.Location;
        var tempRoot = CreateTempDir();
        try
        {
            var pluginsDir = Path.Combine(tempRoot, "plugins");
            Directory.CreateDirectory(pluginsDir);
            File.Copy(libraryPath, Path.Combine(pluginsDir, "plugin-a.dll"));
            File.Copy(libraryPath, Path.Combine(pluginsDir, "plugin-b.dll"));

            var ex = Assert.Throws<InvalidOperationException>(() =>
                PluginLocator.TryFindPluginType(new PluginOptions(), tempRoot));
            Assert.Contains("Multiple DLLs", ex.Message, StringComparison.Ordinal);
        }
        finally
        {
            Directory.Delete(tempRoot, recursive: true);
        }
    }

    private static void AssertPluginType(Type? type)
    {
        Assert.NotNull(type);
        Assert.Equal(nameof(DefaultTagValidation), type.Name);
        Assert.True(typeof(ITagValidation).IsAssignableFrom(type));
    }

    private static string CreateTempDir()
    {
        var dir = Path.Combine(Path.GetTempPath(), "vg-plugin-test-" + Guid.NewGuid());
        Directory.CreateDirectory(dir);
        return dir;
    }
}
