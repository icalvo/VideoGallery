namespace VideoGallery.Library.DefaultPlugin;

/// <summary>
/// Configuration for locating a custom <c>ITagValidation</c> plugin assembly.
/// </summary>
public class PluginOptions
{
    public const string SectionName = "Plugin";

    /// <summary>
    /// Absolute or relative path to a plugin DLL. Relative paths are resolved from the host base directory.
    /// </summary>
    public string? Path { get; set; }

    /// <summary>
    /// Assembly file name (with or without <c>.dll</c>) to look for in the host base directory or <c>plugins/</c>.
    /// </summary>
    public string? Assembly { get; set; }
}
