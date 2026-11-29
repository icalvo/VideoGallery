namespace VideoGallery.Interfaces;

public record TagRule(Func<IVideo, bool> Cond, Func<IVideo, string[]> TagsToAdd, Func<IVideo, string[]> TagsToRemove)
{
    public TagRule(Func<IVideo, bool> cond, Func<IVideo, string[]> tagsToAdd)
    : this(cond, tagsToAdd, tagsToAdd)
    {
    }
}
