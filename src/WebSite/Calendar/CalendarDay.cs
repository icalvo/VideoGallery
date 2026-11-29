namespace VideoGallery.Website.Calendar;

public record CalendarDay(CalendarEvent[] Events, DateOnly Date, string? WatchDayComment);