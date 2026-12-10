using Microsoft.EntityFrameworkCore;
namespace EduApply.Admission.DAL.Configuration;
internal static class ConfigurationPaging
{
    public static async Task<ConfigurationPage<T>> ReadAsync<T>(IQueryable<T> query, ConfigurationQuery options, CancellationToken ct) where T:class
    {
        var total = await query.LongCountAsync(ct);
        var property = options.SortBy == "id" ? "Id" : options.SortBy == "code" ? "Code" : options.SortBy == "sequence" ? "Sequence" : "Name";
        var ordered = options.Descending ? query.OrderByDescending(x => EF.Property<object>(x, property)) : query.OrderBy(x => EF.Property<object>(x, property));
        var offset = ((long)options.Page - 1) * options.PageSize;
        return new(offset > int.MaxValue ? [] : await ordered.ThenBy(x => EF.Property<int>(x, "Id")).Skip((int)offset).Take(options.PageSize).ToListAsync(ct), total);
    }
}
