using System.Linq.Expressions;
using FakeGundamWikiAPI.Modules.Affiliations;
using FakeGundamWikiAPI.Modules.Characters;
using FakeGundamWikiAPI.Modules.Manufacturers;
using FakeGundamWikiAPI.Modules.Series;
using FakeGundamWikiAPI.Modules.Universes;

namespace FakeGundamWikiAPI.Modules.MobileSuits;

public class MobileSuitResponse : AuditableEntity
{
    public int MobileSuitId { get; set; }
    public string MobileSuitName { get; set; } = null!;
    public string MobileSuitUnitType { get; set; } = null!;
    public string MobileSuitFirstSeen { get; set; } = null!;
    public string MobileSuitLastSeen { get; set; } = null!;
    public ManufacturerResponse Manufacturer { get; set; } = null!;
    public SerieResponse Serie { get; set; } = null!;
    public IList<CharacterResponse> Pilots { get; set; } = null!;
}

public static class MobileSuitResponseMapping
{
    public static readonly Expression<Func<MobileSuit, MobileSuitResponse>> Projection =
        x => new MobileSuitResponse
        {
            MobileSuitId = x.MobileSuitId,
            MobileSuitName = x.MobileSuitName,
            MobileSuitUnitType = x.MobileSuitUnitType,
            MobileSuitFirstSeen = x.MobileSuitFirstSeen,
            MobileSuitLastSeen = x.MobileSuitLastSeen,
            Manufacturer = new ManufacturerResponse
            {
                ManufacturerId = x.Manufacturer.ManufacturerId,
                ManufacturerName = x.Manufacturer.ManufacturerName,
                IsActive = x.Manufacturer.IsActive,
                Created = x.Manufacturer.Created,
                CreatedBy = x.Manufacturer.CreatedBy,
                LastModified = x.Manufacturer.LastModified,
                LastModifiedBy = x.Manufacturer.LastModifiedBy
            },
            Serie = new SerieResponse
            {
                SerieId = x.Serie.SerieId,
                SerieName = x.Serie.SerieName,
                Universe = new UniverseResponse
                {
                    UniverseId = x.Serie.Universe.UniverseId,
                    UniverseName = x.Serie.Universe.UniverseName,
                    IsActive = x.Serie.Universe.IsActive,
                    Created = x.Serie.Universe.Created,
                    CreatedBy = x.Serie.Universe.CreatedBy,
                    LastModified = x.Serie.Universe.LastModified,
                    LastModifiedBy = x.Serie.Universe.LastModifiedBy
                },
                IsActive = x.Serie.IsActive,
                Created = x.Serie.Created,
                CreatedBy = x.Serie.CreatedBy,
                LastModified = x.Serie.LastModified,
                LastModifiedBy = x.Serie.LastModifiedBy
            },
            Pilots = x.MobileSuitPilots.Select(p => new CharacterResponse
            {
                CharacterId = p.CharacterId,
                CharacterName = p.Character.CharacterName,
                CharacterAliases = p.Character.CharacterAliases,
                CharacterClassification = p.Character.CharacterClassification,
                CharacterBirthDate = p.Character.CharacterBirthDate,
                CharacterGenderId = p.Character.CharacterGenderId,
                Affiliations = p.Character.CharacterAffiliations.Select(ca => new AffiliationResponse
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
                IsActive = p.Character.IsActive,
                Created = p.Character.Created,
                CreatedBy = p.Character.CreatedBy,
                LastModified = p.Character.LastModified,
                LastModifiedBy = p.Character.LastModifiedBy
            }).ToList(),
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<MobileSuitResponse> ToMobileSuitResponse(this IQueryable<MobileSuit> mobileSuits) =>
        mobileSuits.Select(Projection);
}
