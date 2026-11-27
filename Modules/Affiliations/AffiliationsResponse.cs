using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Modules.Affiliations;

public class AffiliationResponse : AuditableEntity
{
    public int AffiliationId { get; set; }
    public string AffiliationName { get; set; } = null!;
    public string AffiliationPurpose { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class AffiliationResponseMapping
{
    public static readonly Expression<Func<Affiliation, AffiliationResponse>> Projection =
        x => new AffiliationResponse
        {
            AffiliationId = x.AffiliationId,
            AffiliationName = x.AffiliationName,
            AffiliationPurpose = x.AffiliationPurpose,
            IsActive = x.IsActive,
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<AffiliationResponse> ToAffiliationResponse(this IQueryable<Affiliation> affiliations) =>
        affiliations.Select(Projection);
}
