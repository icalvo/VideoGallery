using System.Collections.Frozen;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using VideoGallery.Interfaces;
using VideoGallery.Library.Parsing;

namespace VideoGallery.Library;

public class Application(
    ILogger<Application> logger,
    IDbContextFactory<VideoContext> dbFactory,
    ITagValidation tagValidation,
    IVideoManager videoManager) : ITagValidation
{
    private readonly ILogger<Application> _logger = logger;
    private readonly IDbContextFactory<VideoContext> _dbFactory = dbFactory;
    private readonly ITagValidation _tagValidation = tagValidation;
    private readonly IVideoManager _videoManager = videoManager;

    public static async Task<IDictionary<char, TagCategory>> CategoriesCodeDictionary(VideoContext ctx, CancellationToken ct) =>
        (await ctx.Categories.ToArrayAsync(ct)).ToFrozenDictionary(c => c.Code);
    public async Task<VideoDto[]> GetVideos(QuerySpec q, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var catColors = await CategoriesCodeDictionary(context, ct);
        var namedQueries = await context.Queries.ToDictionaryAsync(cq => cq.Label, cq => cq.Spec.Search, ct);
        var videos = await QueryBuilder.BuildQuery(
            context.Videos.Include(v => v.Tags).Include(v => v.Watches), 
            context.CustomQueryExpressions, 
            VideoContext.AddSorting, 
            q,
            namedQueries).ToArrayAsync(ct);
        return [.. videos
            .Select(v => new VideoDto(v, c => catColors[c]))];
    }
    public async Task<string[]> GetAllTagNames(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return await context.Tags.Select(t => t.Name).ToArrayAsync(ct);
    }

    public async Task SetNumSequences(Guid videoId, int numsequences, CancellationToken ct)
    {
        _logger.LogInformation(" [{Video}]", videoId);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var chosenVideo =
            await context.Videos.FindAsync([videoId], ct)
            ?? throw new Exception("Video not found");
        chosenVideo.NumSequences = numsequences;
        await ApplyCalculatedTagRules(chosenVideo, context, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task WatchVideo(Guid videoId, DateOnly? newDate, CancellationToken ct)
    {
        _logger.LogInformation("Watching [{Video}] at {Date}", videoId, newDate);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var chosenVideo =
            await context.Videos.FindAsync([videoId], ct)
            ?? throw new Exception("Video not found");

        var watchedDate = newDate;

        chosenVideo.Watch(watchedDate);
        await ApplyCalculatedTagRules(chosenVideo, context, ct);
        await ApplyWatchTagRules(chosenVideo, context, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task DeleteWatch(Guid videoId, DateOnly watchDate, CancellationToken ct)
    {
        _logger.LogInformation("Deleting watch of [{Video}] at {Date}", videoId, watchDate);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var video =
            await context.Videos.FindAsync([videoId], ct)
            ?? throw new Exception("Video not found");

        video.RemoveWatch(watchDate);
        await ApplyCalculatedTagRules(video, context, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task UnwatchVideo(Guid videoId, CancellationToken ct)
    {
        _logger.LogInformation("Unwatching [{Video}]", videoId);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var chosenVideo =
            await context.Videos.FindAsync([videoId], ct)
            ?? throw new Exception("Video not found");

        if (chosenVideo.LastViewDate() == null)
            return;

        chosenVideo.Unwatch();
        await ApplyCalculatedTagRules(chosenVideo, context, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task DeleteVideo(Guid videoId, CancellationToken ct)
    {
        _logger.LogInformation("Deleting [{Video}]", videoId);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var video = await context.Videos.FindAsync([videoId], ct);
        if (video == null)
            return;

        await _videoManager.Delete(video.Filename, ct);
        context.Videos.Remove(video);
        await context.SaveChangesAsync(ct);
    }

    public async Task<string?> AddVideo(Video newVideo, string[] tagNames, CancellationToken ct)
    { 
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        context.Videos.Add(newVideo);
        var (tags, error) = await AddTags(tagNames, context, ct);
        if (error is not null) return error;
        newVideo.AddTags(tags);
        error = await ApplyCalculatedTagRules(newVideo, context, ct);
        await context.SaveChangesAsync(ct);
        return error;
    }

    public async Task<string?> AddTagsToVideo(Guid videoId, string[] tagNames, CancellationToken ct)
    {
        _logger.LogInformation("Adding tags [{Tags}] from video [{Video}]", tagNames, videoId);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var video = await context.Videos.FindAsync([videoId], ct) ?? throw new Exception("Video not found");
        var (tags, error) = await AddTags(tagNames, context, ct);
        if (error is not null) return error;
        video.AddTags(tags);
        var error2 = await ApplyCalculatedTagRules(video, context, ct);
        await context.SaveChangesAsync(ct);
        return error2;
    }

    public async Task<string?> DeleteTagsFromVideo(Guid videoId, Guid tagId, CancellationToken ct)
    {
        _logger.LogInformation("Deleting tag [{Tag}] from video [{Video}]", tagId, videoId);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var video = await context.Videos.FindAsync([videoId], ct) ?? throw new Exception("Video not found");
        video.RemoveTags(video.Tags.Single(x => x.Id == tagId));
        var error = await ApplyCalculatedTagRules(video, context, ct);
        await context.SaveChangesAsync(ct);
        return error;
    }

    private static async Task<(Tag[] tags, string? error)> AddTags(
        string[] tagNames,
        VideoContext context, CancellationToken ct)
    {
        var existingTags = await context.Tags.Where(t => tagNames.Contains(t.Name)).ToArrayAsync(ct);
        var tagNamesToCreate = tagNames.Except(existingTags.Select(t => t.Name)).ToArray();
        var createdTags = new List<Tag>();
        foreach (var tagName in tagNamesToCreate)
        {
            var tag = new Tag(tagName);
            createdTags.Add(tag);
            await context.Tags.AddAsync(tag, ct);
        }

        return ([.. createdTags.Concat(existingTags)], null);
    }

    public async Task UpdateVideo(Guid id, TimeSpan? duration, int numSequences, string? comments, CancellationToken ct)
    {
        _logger.LogInformation("Updating [{Video}]", id);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var chosenVideo =
            await context.Videos.FindAsync([id], ct)
            ?? throw new Exception("Video not found");
        if (duration != null)
            chosenVideo.Duration = duration.Value;
        chosenVideo.NumSequences = numSequences;
        chosenVideo.Comments = comments;
        await ApplyCalculatedTagRules(chosenVideo, context, ct);
        await context.SaveChangesAsync(ct);
    }

    public async Task UpdateWatchDescription(Guid videoId, DateOnly date, string? description, CancellationToken ct)
    {
        _logger.LogInformation("Updating watch description for video [{Video}] on {Date}", videoId, date);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var video = await context.Videos.FindAsync([videoId], ct) ?? throw new Exception("Video not found");
        var watch = await context.Watches.FirstAsync(w => w.VideoId == videoId && w.Date == date, ct);
        watch.Description = description;
        await ApplyCalculatedTagRules(video, context, ct);
        await context.SaveChangesAsync(ct);
    }
    public async Task SetWatchDayComment(DateOnly date, string? comment, CancellationToken ct)
    {
        _logger.LogInformation("Updating watch day comment for {Date}", date);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var watchDayComment = await context.WatchDayComments.FindAsync([date], ct);
        if (watchDayComment == null)
        {
            if (string.IsNullOrWhiteSpace(comment)) return;
            watchDayComment = new WatchDayComment(date, comment);
            context.WatchDayComments.Add(watchDayComment);
        }
        else
        {
            if (string.IsNullOrWhiteSpace(comment)) 
                context.WatchDayComments.Remove(watchDayComment);
            else
                watchDayComment.Comment = comment;
        } 

        await context.SaveChangesAsync(ct);
    }

    public async Task<VideoDto> GetVideoById(Guid id, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var video = await context.Videos.FindAsync([id], ct);
        if (video == null)
            throw new Exception("Video not found");
        var catColors = await CategoriesCodeDictionary(context, ct);
        return new VideoDto(video, c => catColors[c]);
    }

    public async Task<QuerySpec> GetStandardQuery(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return (await context.Queries.SingleAsync(CustomQuery.DefaultQueryExpression, ct)).Spec;
    }

    public async Task<CustomQuery[]> GetCustomQueries(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return await context.Queries.ToArrayAsync(ct);
    }

    public async Task RecalculateCalculatedTags(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var videos = await context.Videos.ToArrayAsync(ct);
        var unprocessed = await context.Tags.SingleAsync(t => t.Name == "x:unprocessed", ct);
        var isError = false;
        foreach (var video in videos)
        {
            var error = await ApplyCalculatedTagRules(video, context, ct);
            if (error is not null)
            {
                video.AddTags(unprocessed);
                _logger.LogError("{Error}", error);
                isError = true;
            }
        }
        await context.SaveChangesAsync(ct);
        if (isError) throw new Exception("Error recalculating calculated tags; videos have been marked as unprocessed");
    }

    private Task<string?> ApplyCalculatedTagRules(Video chosenVideo, VideoContext context, CancellationToken ct)
        => ApplyTagRules(chosenVideo, context, _tagValidation.CalculatedTagRules, ct);
    private Task<string?> ApplyWatchTagRules(Video chosenVideo, VideoContext context, CancellationToken ct)
        => ApplyTagRules(chosenVideo, context, _tagValidation.WatchTagRules, ct);
    private async Task<string?> ApplyTagRules(Video chosenVideo, VideoContext context, IEnumerable<TagRule> tagRules, CancellationToken ct)
    {
        List<string> calculatedTagNamesToAdd = [];
        List<string> tagsToRemove = [];
        foreach (var calculatedTagRule in tagRules)
        {
            if (calculatedTagRule.Cond(chosenVideo))
            {
                var tagsToAddByThisRule = calculatedTagRule.TagsToAdd(chosenVideo)
                    .Except(chosenVideo.Tags.Select(t => t.Name)).ToArray();
                calculatedTagNamesToAdd.AddRange(tagsToAddByThisRule);
            }
            else
            {
                var tagsToRemoveByThisRule = calculatedTagRule.TagsToRemove(chosenVideo)
                    .Intersect(chosenVideo.Tags.Select(t => t.Name)).ToArray();
                tagsToRemove.AddRange(tagsToRemoveByThisRule);
            }
        }
        if (calculatedTagNamesToAdd.Count == 0 && tagsToRemove.Count == 0) return null;
        var (calculatedTags, error) = await AddTags([.. calculatedTagNamesToAdd], context, ct);
        if (error is not null) return error;
        var newTagSet = chosenVideo.Tags
            .UnionBy(calculatedTags, t => t.Id)
            .ExceptBy(tagsToRemove, t => t.Name).ToArray();
        error = _tagValidation.ValidateTags(newTagSet);
        if (error is null)
        {
            chosenVideo.ReplaceTags(newTagSet);
        }

        return error;
    }

    public string? ValidateTags(IEnumerable<ITag> tags)
    {
        return _tagValidation.ValidateTags(tags);
    }

    public IEnumerable<TagRule> CalculatedTagRules => _tagValidation.CalculatedTagRules;
    public IEnumerable<TagRule> WatchTagRules => _tagValidation.WatchTagRules;

    public string VideoEventTitle(IVideo video)
    {
        return _tagValidation.VideoEventTitle(video);
    }

    public string VideoEventTooltip(IVideo video)
    {
        return _tagValidation.VideoEventTooltip(video);
    }

    public async Task<int> GetVideosCount(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return await context.Videos.CountAsync(ct);
    }

    public async Task UpsertCustomQuery(string queryName, QuerySpec querySpec, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryName);
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        if (context.Queries.FirstOrDefault(q => q.Label == queryName) is {} existingQuery)
        {
            existingQuery.Spec = querySpec;
            context.Queries.Update(existingQuery);
        }
        else
        {
            await context.Queries.AddAsync(new CustomQuery(Guid.NewGuid(), queryName, querySpec), ct);
        }
        
        await context.SaveChangesAsync(ct);
    }

    public async Task<string?> RenameCustomQuery(string queryName, string newQueryName, CancellationToken ct)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(queryName);
        ArgumentException.ThrowIfNullOrWhiteSpace(newQueryName);
        if (queryName == newQueryName) return null;

        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var query = context.Queries.SingleOrDefault(q => q.Label == queryName);
        if (query is null) return "Query not found";
        if (query.IsDefaultQuery) return "Cannot rename default query";
        if (context.Queries.Any(q => q.Label == newQueryName)) return "A query with that name already exists";

        foreach (var q in context.Queries)
        {
            if (!QueryReferences.ContainsReference(q.Spec.Search, queryName))
                continue;
            q.Spec = new QuerySpec(
                QueryReferences.RewriteReferences(q.Spec.Search, queryName, newQueryName),
                q.Spec.SortType,
                q.Spec.SortField);
        }

        query.Rename(newQueryName);
        await context.SaveChangesAsync(ct);
        return null;
    }
    
    public async Task<string?> DeleteCustomQuery(string queryName, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var query = context.Queries.SingleOrDefault(q => q.Label == queryName);
        if (query != null)
        {
            if (query.IsDefaultQuery) return "Cannot delete default query";
            var isReferenced = context.Queries
                .Where(q => q.Label != queryName)
                .AsEnumerable()
                .Any(q => QueryReferences.ContainsReference(q.Spec.Search, queryName));
            if (isReferenced) return "Cannot delete query because it is used in other queries";
            context.Queries.Remove(query);
        }

        await context.SaveChangesAsync(ct);
        return null;
    }

    public async Task<YearlyStat[]> GetYearlyStats(CancellationToken ct, DateOnly? asOfDate = null)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var today = asOfDate ?? DateOnly.FromDateTime(DateTime.Today);
        var globalStats = await context.Database.SqlQueryRaw<YearlyStat>("""
            with all_dates as
                (select "Date" from "Watches" where "Date" is not null union select "Date" from "NoVideoEvents")
            select
                null::int "year",
                count("Date")::int count,
                min("Date") mindate,
                {0} maxdate,
                ({0} - min("Date"))::float8 / count("Date")::float8 avgFrequencyInDays
            from all_dates
            """, today).ToArrayAsync(ct);
        var yearlyStats = await context.Database.SqlQueryRaw<YearlyStat>("""
            with all_dates as
                (select "Date" from "Watches" where "Date" is not null union select "Date" from "NoVideoEvents"),
            first_year as
                (select date_part('year', min("Date"))::int yr, min("Date") dt from all_dates),
            counts as
                (select date_part('year', "Date")::int dyear, count("Date")::int count
                 from all_dates
                 group by date_part('year', "Date")),
            ranges as
                (select
                    dyear, count,
                    case when dyear = (select yr from first_year)
                         then (select dt from first_year)
                         else make_date(dyear, 1, 1) end mindate,
                    case when dyear = date_part('year', {0}::date)::int
                         then {0}
                         else make_date(dyear, 12, 31) end maxdate
                 from counts)
            select
                dyear "year",
                count,
                mindate,
                maxdate,
                (maxdate - mindate)::float8 / count::float8 avgFrequencyInDays
            from ranges
            order by dyear asc
            """, today).ToArrayAsync(ct);
        return [.. globalStats.Concat(yearlyStats)];
    }

    public async Task<VideoDto[]> GetVideosPerDate(DateOnly startDate, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return [.. (await context.Videos.Where(v => v.Watches.Any(w => w.Date >= startDate)).ToArrayAsync(ct))
            .Select(v => new VideoDto(v))];
    }

    public async Task<NoVideoEvent[]> GetNoVideoEvents(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return await context.NoVideoEvents.ToArrayAsync(ct);
    }

    public async Task AddNoVideoEvent(DateOnly date, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        if (await context.NoVideoEvents.AnyAsync(e => e.Date == date, ct))
            return;
        context.NoVideoEvents.Add(new NoVideoEvent(date));
        await context.SaveChangesAsync(ct);
    }

    public async Task RemoveNoVideoEvent(DateOnly date, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var existing = await context.NoVideoEvents.FirstOrDefaultAsync(e => e.Date == date, ct);
        if (existing is null)
            return;
        context.NoVideoEvents.Remove(existing);
        await context.SaveChangesAsync(ct);
    }

    public async Task<DateOnly?> FirstEvent(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var d1 = (await context.NoVideoEvents.OrderBy(e => e.Date).FirstOrDefaultAsync(ct))?.Date;
        var d2 = (await context.Watches.Where(e => e.Date.HasValue).OrderBy(e => e.Date).FirstOrDefaultAsync(ct))?.Date;
        if (d1 is not null && d2 is not null) return d1 < d2 ? d1 : d2;
        return d1 ?? d2;
    }

    public async Task<TagCategory[]> GetCategories(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return await context.Categories.OrderBy(c => c.Name).ToArrayAsync(ct);
    }

    public async Task<TagCategoryDetail[]> GetCategoryDetails(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return await context.Categories
            .OrderBy(c => c.Name)
            .Select(c => new TagCategoryDetail(c, c.Tags.Count))
            .ToArrayAsync(ct);
    }

    public async Task<TagDetail[]> GetTags(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var x = context.Tags.Select(t => new TagDetail(new TagDto(t, t.Category!), t.Category!, t.Videos.Count));
        return await x.ToArrayAsync(ct);
    }

    public async Task DeleteTag(Guid tagId, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var tag = await context.Tags
            .Include(t => t.Videos)
            .FirstOrDefaultAsync(t => t.Id == tagId, ct);
        if (tag is null) return;
        context.Tags.Remove(tag);
        await context.SaveChangesAsync(ct);
    }

    public async Task DeleteCategory(char categoryId, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var category = await context.Categories
            .Include(c => c.Tags)
            .FirstOrDefaultAsync(c => c.Code == categoryId, ct);
        if (category is null) return;
        context.Categories.Remove(category);
        await context.SaveChangesAsync(ct);
    }

    public async Task CreateCategory(char categoryId, string name, string foregroundColor, string backgroundColor, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var category = new TagCategory(name, categoryId, new TagCategoryColor(foregroundColor), new TagCategoryColor(backgroundColor));
        context.Categories.Add(category);
        await context.SaveChangesAsync(ct);
    }

    public async Task UpdateCategory(char categoryId, string name, string foregroundColor, string backgroundColor, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var category = await context.Categories.FindAsync([categoryId], ct);
        if (category is null) return;
        category.Update(name, new TagCategoryColor(foregroundColor), new TagCategoryColor(backgroundColor));
        await context.SaveChangesAsync(ct);
    }

    public async Task CreateTag(char categoryId, string tagText, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var tag = new Tag(Tag.Compose(categoryId, tagText));
        context.Tags.Add(tag);
        await context.SaveChangesAsync(ct);
    }

    public async Task RenameTag(Guid tagId, string newTagText, CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        var tag = await context.Tags.FindAsync([tagId], ct);
        if (tag is null) return;
        tag.TagText = newTagText;
        await context.SaveChangesAsync(ct);
    }

    public async Task<WatchDayComment[]> GetWatchDayComments(CancellationToken ct)
    {
        await using var context = await _dbFactory.CreateDbContextAsync(ct);
        return await context.WatchDayComments.ToArrayAsync(ct);
    }
}