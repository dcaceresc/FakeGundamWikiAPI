using System.Linq.Expressions;
using FakeGundamWikiAPI.Modules.Affiliations;

namespace FakeGundamWikiAPI.Modules.Characters;

public class CharacterResponse : AuditableEntity
{
    public int CharacterId { get; set; }
    public string CharacterName { get; set; } = null!;
    public string CharacterAliases { get; set; } = null!;
    public string CharacterClassification { get; set; } = null!;
    public string CharacterBirthDate { get; set; } = null!;
    public int CharacterGenderId { get; set; }
    public IList<AffiliationResponse> Affiliations { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class CharacterResponseMapping
{
    public static readonly Expression<Func<Character, CharacterResponse>> Projection =
        x => new CharacterResponse
        {
            CharacterId = x.CharacterId,
            CharacterName = x.CharacterName,
            CharacterAliases = x.CharacterAliases,
            CharacterClassification = x.CharacterClassification,
            CharacterBirthDate = x.CharacterBirthDate,
            CharacterGenderId = x.CharacterGenderId,
            Affiliations = x.CharacterAffiliations.Select(ca => new AffiliationResponse
            {
                AffiliationId = ca.Affiliation.AffiliationId,
                AffiliationName = ca.Affiliation.AffiliationName,
                AffiliationPurpose = ca.Affiliation.AffiliationPurpose,
                IsActive = ca.Affiliation.IsActive,
                Created = ca.Affiliation.Created,
                CreatedBy = ca.Affiliation.CreatedBy,
                LastModified = ca.Affiliation.LastModified,
                LastModifiedBy = ca.Affiliation.LastModifiedBy
            }).ToList(),
            IsActive = x.IsActive,
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<CharacterResponse> ToCharacterResponse(this IQueryable<Character> characters) =>
        characters.Select(Projection);
}
