using System.Linq.Expressions;
using FakeGundamWikiAPI.Modules.Universes;

namespace FakeGundamWikiAPI.Modules.Series;

public class SerieResponse : AuditableEntity
{
    public int SerieId { get; set; }
    public string SerieName { get; set; } = null!;
    public UniverseResponse Universe { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class SerieResponseMapping
{
    public static readonly Expression<Func<Serie, SerieResponse>> Projection =
        x => new SerieResponse
        {
            SerieId = x.SerieId,
            SerieName = x.SerieName,
            Universe = new UniverseResponse
            {
                UniverseId = x.Universe.UniverseId,
                UniverseName = x.Universe.UniverseName,
                IsActive = x.Universe.IsActive,
                Created = x.Universe.Created,
                CreatedBy = x.Universe.CreatedBy,
                LastModified = x.Universe.LastModified,
                LastModifiedBy = x.Universe.LastModifiedBy
            },
            IsActive = x.IsActive,
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<SerieResponse> ToSerieResponse(this IQueryable<Serie> series) =>
        series.Select(Projection);
}
