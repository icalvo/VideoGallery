using System.Linq.Expressions;

namespace VideoGallery.Library.Parsing;

public static class QueryableExtensions
{
    public static IQueryable<TSource> Sort<TSource, TKey>(
        this IQueryable<TSource> q,
        SortingType sortType,
        Expression<Func<TSource, TKey>> keySelector
    )
    {
        var isAlreadyOrdered = q.Expression.Type == typeof(IOrderedQueryable<TSource>);
        return sortType switch
        {
            SortingType.Ascending when isAlreadyOrdered && q is IOrderedQueryable<TSource> oq => oq.ThenBy(keySelector),
            SortingType.Descending when isAlreadyOrdered && q is IOrderedQueryable<TSource> oq => oq.ThenByDescending(keySelector),
            SortingType.Ascending => q.OrderBy(keySelector),
            SortingType.Descending => q.OrderByDescending(keySelector),
            _ => q
        };
    }
}