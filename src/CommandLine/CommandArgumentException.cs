namespace VideoGallery.CommandLine;

public class CommandArgumentException(string message, Exception? innerException = null)
    : Exception(message, innerException)
{
    public CommandArgumentException()
        : this("Invalid command argument")
    {
    }

    public CommandArgumentException(string message)
        : this(message, null)
    {
    }
}