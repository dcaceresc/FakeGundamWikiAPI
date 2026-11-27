using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Modules.Manufacturers;

public class ManufacturerResponse : AuditableEntity
{
    public int ManufacturerId { get; set; }
    public string ManufacturerName { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class ManufacturerResponseMapping
{
    public static readonly Expression<Func<Manufacturer, ManufacturerResponse>> Projection =
        x => new ManufacturerResponse
        {
            ManufacturerId = x.ManufacturerId,
            ManufacturerName = x.ManufacturerName,
            IsActive = x.IsActive,
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<ManufacturerResponse> ToManufacturerResponse(this IQueryable<Manufacturer> manufacturers) =>
        manufacturers.Select(Projection);
}
