using VideoGallery.Interfaces;

namespace VideoGallery.Library;

public class Video(
    Guid id,
    string filename,
    TimeSpan duration,
    int numSequences,
    string? comments) : IVideo
{
    private readonly HashSet<Tag> _tags = [];
    private readonly HashSet<Watch> _watches = [];

    public Guid Id { get; set; } = id;
    public string Filename { get; private set; } = filename;
    public TimeSpan Duration { get; set; } = duration;
    public int NumSequences { get; set; } = numSequences;
    public string TagsRep => Tags.Select(t => t.Name).OrderBy(x => x).StrJoin(", ");
    public string? Comments { get; set; } = comments;
    public IEnumerable<Watch> Watches => _watches;
    IEnumerable<ITag> IVideo.Tags => _tags;
    IEnumerable<IWatch> IVideo.Watches => _watches;
    public IEnumerable<Tag> Tags => _tags;
    public void Watch(DateOnly? now)
    {
        _watches.Add(new Watch(Id, now));
    }

    public void Unwatch()
    {
        _watches.Clear();
    }

    public TimeSpan AverageSequenceDuration()
    {
        return Duration / NumSequences;
    }

    public void RemoveWatch(DateOnly watchDate)
    {
        _watches.Where(w => w.Date == watchDate)
            .ToList()
            .ForEach(w => _watches.Remove(w));
    }

    public void RemoveTags(params ITag[] tagsToRemove)
    {
        foreach (var tag in tagsToRemove)
        {
            _tags.Remove((Tag)tag);
        }
    }

    public void AddTags(params Tag[] tagsToAdd)
    {
        foreach (var tag in tagsToAdd) _tags.Add(tag);
    }

    public void ReplaceTags(Tag[] newTagSet)
    {
        _tags.Clear();
        AddTags(newTagSet);
    }
}
