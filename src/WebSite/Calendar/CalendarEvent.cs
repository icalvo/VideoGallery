namespace VideoGallery.Website.Calendar;

public record CalendarEvent(string Title, string Tooltip, Guid? Id = null, string? Description = null);