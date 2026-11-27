using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Modules.Universes;

public class UniverseResponse : AuditableEntity
{
    public int UniverseId { get; set; }
    public string UniverseName { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class UniverseResponseMapping
{
    public static readonly Expression<Func<Universe, UniverseResponse>> Projection =
        x => new UniverseResponse
        {
            UniverseId = x.UniverseId,
            UniverseName = x.UniverseName,
            IsActive = x.IsActive,
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<UniverseResponse> ToUniverseResponse(this IQueryable<Universe> universes) =>
        universes.Select(Projection);
}
