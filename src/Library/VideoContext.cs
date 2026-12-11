using System.Globalization;
using System.Linq.Expressions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using MockQueryable;
using VideoGallery.Interfaces;
using VideoGallery.Library.Parsing;

namespace VideoGallery.Library;

public class VideoContext(DbContextOptions<VideoContext> options) : DbContext(options)
{
    public DbSet<Video> Videos { get; set; }
    public DbSet<NoVideoEvent> NoVideoEvents { get; set; }
    public DbSet<Watch> Watches { get; set; }
    public DbSet<Tag> Tags { get; set; }
    public DbSet<TagCategory> Categories { get; set; }
    public DbSet<CustomQuery> Queries { get; set; }
    public DbSet<WatchDayComment> WatchDayComments { get; set; }
    
    private static readonly string[] DurationFormats = ["%m", "m':'ss"];

    private Expression<Func<Video, bool>> CategoryRecentlyRepeatedExpression(string a)
    {
        var split = a.Split(',');
        if (split.Length != 2) throw new Exception("Invalid catrep expression");
        var category = split[0][0];
        var date = ParseRelativeLookbackDate(split[1]);
        var recentArtistTags =
            Videos.Where(v => v.Watches.Max(w => w.Date) >= date)
                .SelectMany(x => x.Tags)
                .Distinct()
                .Where(t => t.TagCategoryId == category)
                .Select(t => t.Name)
                .ToList();
        return v => v.Tags.Any(t => t.TagCategoryId == category && recentArtistTags.Contains(t.Name));
    }

    private static Expression<Func<Video, bool>> MaxDurExpression(string a)
    {
        var timeSpan = TimeSpan.ParseExact(a, DurationFormats, CultureInfo.InvariantCulture);
        return v => v.Duration <= timeSpan;
    }

    private static Expression<Func<Video, bool>> MinDurExpression(string a)
    {
        var timeSpan = TimeSpan.ParseExact(a, DurationFormats, CultureInfo.InvariantCulture);
        return v => v.Duration >= timeSpan;
    }

    private Expression<Func<Video, bool>> FilenameExpression(string a)
    {
        return Database.GetDbConnection().GetType().Name switch
        {
            "NpgsqlConnection" => v => EF.Functions.ILike(v.Filename, $"%{a}%"),
            _ => v => v.Filename.Contains(a)
        };
    }

    private static DateOnly ParseRelativeLookbackDate(string a) =>
        a.EndsWith('m', StringComparison.Ordinal)
            ? DateOnly.FromDateTime(DateTime.Today).AddMonths(-int.Parse(a[..^1], CultureInfo.InvariantCulture))
            : a.EndsWith('y', StringComparison.Ordinal)
                ? DateOnly.FromDateTime(DateTime.Today).AddYears(-int.Parse(a[..^1], CultureInfo.InvariantCulture))
                : throw new Exception("Invalid relative date format; use Nm or Ny (e.g. 3m, 1y)");

    private static Expression<Func<Video, bool>> LastViewExpression(string a)
    {
        if (a == "unknown")
            // Watched, but every watch has a null date (grid shows "W")
            return v => v.Watches.Any() && v.Watches.All(w => w.Date == null);

        var date = ParseRelativeLookbackDate(a);
        return v => v.Watches.Max(w => w.Date) >= date;
    }
    public IQueryable<CustomQueryExpression<Video>> CustomQueryExpressions => new[]
    {
        CustomQueryExpression<Video>.Prefix("catrep:", CategoryRecentlyRepeatedExpression),
        CustomQueryExpression<Video>.Prefix("maxdur:", MaxDurExpression),
        CustomQueryExpression<Video>.Prefix("mindur:", MinDurExpression),
        CustomQueryExpression<Video>.Prefix("lastview:", LastViewExpression),
        // StartsWith must omit StringComparison: EF cannot translate the Ordinal overload to SQL.
#pragma warning disable CA1310
        new(x => x.EndsWith(':', StringComparison.Ordinal), x => v => v.Tags.Any(t => t.Name.StartsWith(x))),
#pragma warning restore CA1310
        new(x => x.Contains(':', StringComparison.Ordinal), x => v => v.Tags.Any(t => t.Name == x)),
        CustomQueryExpression<Video>.Default(FilenameExpression)
    }.BuildMock();
    public static IQueryable<Video> AddSorting(IQueryable<Video> q, QuerySpec querySpec) =>
        querySpec.SortField switch
        {
            nameof(Video.Filename) => q.Sort(querySpec.SortType, x => x.Filename),
            nameof(Video.Comments) => q.Sort(querySpec.SortType, x => x.Comments),
            nameof(Video.Duration) => q.Sort(querySpec.SortType, x => x.Duration),
            nameof(Video.NumSequences) => q.Sort(querySpec.SortType, x => x.NumSequences),
            nameof(VideoExtensions.LastViewDate) => querySpec.SortType switch
            {
                SortingType.Ascending => q
                    .OrderBy(x => x.Watches.Any())
                    .ThenBy(x => x.Watches.Max(w => w.Date) != null)
                    .ThenBy(x => x.Watches.Max(w => w.Date)),
                SortingType.Descending => q
                    .OrderByDescending(x => x.Watches.Any())
                    .ThenByDescending(x => x.Watches.Max(w => w.Date) != null)
                    .ThenByDescending(x => x.Watches.Max(w => w.Date)),
                _ => q
            },
            _ => q
        };

    // Instantiated by EF Core via HaveConversion<TagCategoryColorConverter>().
    internal sealed class TagCategoryColorConverter : ValueConverter<TagCategoryColor, string>
    {
        public TagCategoryColorConverter()
        : base(c => c.CssName, c => new TagCategoryColor(c))
        {
        }
    }
    protected override void ConfigureConventions(ModelConfigurationBuilder configurationBuilder)
    {
        configurationBuilder.Properties<TagCategoryColor>()
            .HaveConversion<TagCategoryColorConverter>();
        configurationBuilder.Properties<SortingType>()
            .HaveConversion<EnumToStringConverter<SortingType>>();
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        _ = modelBuilder.Entity<Video>(v =>
        {
            v.HasKey(x => x.Id);
            v.Property(x => x.Filename).HasMaxLength(255).HasComment("File name");
            v.Property(x => x.Duration).HasComment("Video duration");
            v.Property(x => x.NumSequences).HasComment("# of sequences");
            v.Property(x => x.Comments).HasComment("Comments");
            v.Navigation(x => x.Watches).AutoInclude();
            v.HasMany(x => x.Tags)
                .WithMany(x => x.Videos)
                .UsingEntity(
                    r => r.HasOne(typeof(Tag)).WithMany().HasForeignKey("TagsId"),
                    l => l.HasOne(typeof(Video)).WithMany().HasForeignKey("VideoId"));
            v.Navigation(x => x.Tags).AutoInclude();
        });
        _ = modelBuilder.Entity<TagCategory>(c =>
        {
            c.HasKey(c => c.Code);
            c.Property(c => c.Code).ValueGeneratedNever();
            c.HasMany<Tag>(t => t.Tags)
                .WithOne(t => t.Category)
                .HasForeignKey(e => e.TagCategoryId)
                .IsRequired();
        });
        modelBuilder.Entity<NoVideoEvent>().HasKey(x => x.Date);
        modelBuilder.Entity<WatchDayComment>().HasKey(x => x.Date);
        _ = modelBuilder.Entity<Watch>(w =>
        {
            w.Property(x => x.Id).HasDefaultValueSql("gen_random_uuid()");
            w.HasIndex(x => new { x.VideoId, x.Date }).IsUnique();
        });
        _ = modelBuilder.Entity<Tag>(t =>
        {
            t.HasKey(x => x.Id);
            t.ToTable("Tag");
            t.Property(x => x.TagText).HasMaxLength(60);
        });
        modelBuilder.Entity<CustomQuery>().ComplexProperty(q => q.Spec, x => x.IsRequired());
    }
}
