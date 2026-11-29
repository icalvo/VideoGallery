namespace VideoGallery.CommandLine.Utils.Parsing;

public record ParseStatus<T> : ParseStatus<T, string>
{
    public ParseStatus(string[] Args, string? ErrorMessage = null)
        : base(Args, ErrorMessage)
    {
    }

    public ParseStatus(T Value, string[] Args, string? ErrorMessage = null) : base(Value, Args, ErrorMessage)
    {
    }
}