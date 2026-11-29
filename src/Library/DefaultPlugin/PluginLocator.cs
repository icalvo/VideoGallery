using System.Reflection;
using System.Runtime.Loader;
using VideoGallery.Interfaces;

namespace VideoGallery.Library.DefaultPlugin;

public static class PluginLocator
{
    public static Type? TryFindPluginType(PluginOptions? options = null, string? baseDirectory = null)
    {
        options ??= new PluginOptions();
        var baseDir = baseDirectory
                      ?? Path.GetDirectoryName(typeof(PluginLocator).Assembly.Location)
                      ?? Environment.CurrentDirectory;

        if (!string.IsNullOrWhiteSpace(options.Path))
        {
            var resolved = ResolvePath(baseDir, options.Path);
            return FindPluginTypeInAssembly(resolved, excludeLibraryAssembly: false);
        }

        if (!string.IsNullOrWhiteSpace(options.Assembly))
        {
            var fileName = EnsureDllExtension(options.Assembly);
            var candidates = new[]
            {
                Path.Combine(baseDir, "plugins", fileName),
                Path.Combine(baseDir, fileName),
            };
            var match = candidates.FirstOrDefault(File.Exists)
                        ?? throw new FileNotFoundException(
                            $"Plugin assembly '{fileName}' was not found under '{baseDir}' or '{Path.Combine(baseDir, "plugins")}'.");
            return FindPluginTypeInAssembly(match, excludeLibraryAssembly: false);
        }

        var pluginsDir = Path.Combine(baseDir, "plugins");
        if (Directory.Exists(pluginsDir))
        {
            var pluginDlls = Directory.GetFiles(pluginsDir, "*.dll");
            if (pluginDlls.Length == 1)
            {
                return FindPluginTypeInAssembly(pluginDlls[0], excludeLibraryAssembly: false);
            }

            if (pluginDlls.Length > 1)
            {
                throw new InvalidOperationException(
                    "Multiple DLLs found in the plugins folder. Set Plugin:Assembly or Plugin:Path to choose one.");
            }
        }

        return TryFindPluginTypeByScanning(baseDir);
    }

    private static Type? TryFindPluginTypeByScanning(string baseDir)
    {
        var libraryLocation = typeof(PluginLocator).Assembly.Location;
        var ctx = new AssemblyLoadContext("PluginLoader", isCollectible: true);
        try
        {
            var assemblyPath = Directory.GetFiles(baseDir, "*.dll")
                .FirstOrDefault(filePath =>
                {
                    if (string.Equals(filePath, libraryLocation, StringComparison.OrdinalIgnoreCase))
                    {
                        return false;
                    }

                    try
                    {
                        var asm = ctx.LoadFromAssemblyPath(filePath);
                        return FindPublicPluginType(asm) != null;
                    }
                    catch (BadImageFormatException)
                    {
                        return false;
                    }
                    catch (ReflectionTypeLoadException)
                    {
                        return false;
                    }
                });

            return assemblyPath is null
                ? null
                : FindPluginTypeInAssembly(assemblyPath, excludeLibraryAssembly: true);
        }
        finally
        {
            ctx.Unload();
        }
    }

    private static Type? FindPluginTypeInAssembly(string assemblyPath, bool excludeLibraryAssembly)
    {
        if (!File.Exists(assemblyPath))
        {
            throw new FileNotFoundException($"Plugin assembly not found: {assemblyPath}", assemblyPath);
        }

        var libraryLocation = typeof(PluginLocator).Assembly.Location;
        if (excludeLibraryAssembly
            && string.Equals(assemblyPath, libraryLocation, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var asm = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.GetFullPath(assemblyPath));
        return FindPublicPluginType(asm)
               ?? throw new InvalidOperationException(
                   $"Assembly '{assemblyPath}' does not contain a public class implementing ITagValidation.");
    }

    private static Type? FindPublicPluginType(Assembly asm)
    {
        Type[] types;
        try
        {
            types = asm.GetTypes();
        }
        catch (ReflectionTypeLoadException ex)
        {
            types = [.. ex.Types.OfType<Type>()];
        }

        // Prefer types that hosts can construct with Activator.CreateInstance / DI type activation.
        // (Application also implements ITagValidation but requires injected dependencies.)
        return types.FirstOrDefault(t =>
            t is { IsClass: true, IsPublic: true, IsAbstract: false }
            && t.IsAssignableTo(typeof(ITagValidation))
            && t.GetConstructor(Type.EmptyTypes) != null);
    }

    private static string ResolvePath(string baseDir, string path) =>
        Path.IsPathRooted(path) ? path : Path.GetFullPath(Path.Combine(baseDir, path));

    private static string EnsureDllExtension(string assemblyName) =>
        assemblyName.EndsWith(".dll", StringComparison.OrdinalIgnoreCase)
            ? assemblyName
            : assemblyName + ".dll";
}
