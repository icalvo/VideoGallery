using VideoGallery.Interfaces;
using VideoGallery.Library;
using VideoGallery.Library.Parsing;

namespace VideoGallery.CommandLine.Listing;

public record GridSettings(
    string Query,
    string? SortField,
    SortingType SortType,
    bool PrintIndexes,
    int Page = 0,
    int PageSize = 20)
{
    public GridSettings ParseSort(string[] args)
    {
        if (args.Length == 0)
        {
            return this with { SortField = null, SortType = SortingType.None, Page = 0 };
        }

        if (args.Length > 2)
        {
            throw new CommandArgumentException("Usage: sort <name|duration|comments|seqs|date> [asc|desc]");
        }

        var field = args[0].ToUpperInvariant() switch
        {
            "NAME" or "FILENAME" => nameof(Video.Filename),
            "DURATION" => nameof(Video.Duration),
            "COMMENTS" => nameof(Video.Comments),
            "SEQS" or "NUMSEQUENCES" => nameof(Video.NumSequences),
            "DATE" or "LASTVIEWDATE" => nameof(VideoExtensions.LastViewDate),
            _ => throw new CommandArgumentException($"Unknown sort field '{args[0]}'. Use: name, duration, comments, seqs, date.")
        };

        var sortType = args.Length == 1
            ? SortingType.Ascending
            : args[1].ToUpperInvariant() switch
            {
                "ASC" => SortingType.Ascending,
                "DESC" => SortingType.Descending,
                _ => throw new CommandArgumentException($"Unknown sort direction '{args[1]}'. Use: asc, desc.")
            };

        return this with { SortField = field, SortType = sortType, Page = 0 };
    }

    public override string ToString()
    {
        var queryPart = string.IsNullOrWhiteSpace(Query) ? "" : $"[q:{Query}]";
        var sortPart = SortType == SortingType.None || string.IsNullOrEmpty(SortField)
            ? ""
            : $"[sort:{SortField} {(SortType == SortingType.Ascending ? "asc" : "desc")}]";
        var pagePart = $"[p:{Page + 1}]";
        return $"{queryPart}{sortPart}{pagePart}";
    }
}
