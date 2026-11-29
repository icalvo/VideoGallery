namespace VideoGallery.Library;

public class WatchDayComment(DateOnly date, string comment)
{
    public string Comment { get; set; } = comment;
    public DateOnly Date { get; private set; } = date;
}
