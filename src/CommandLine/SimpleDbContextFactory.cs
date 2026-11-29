using Microsoft.EntityFrameworkCore;
using VideoGallery.Library;

namespace VideoGallery.CommandLine;

public class SimpleDbContextFactory(string cnxstr) : IDbContextFactory<VideoContext>
{
    public VideoContext CreateDbContext() =>
        new(
            new DbContextOptionsBuilder<VideoContext>()
                .UseNpgsql(cnxstr)
                .Options);
}