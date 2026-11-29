namespace VideoGallery.Library;

public class NoVideoEvent(DateOnly date)
{
    public DateOnly Date { get; private set; } = date;
}
