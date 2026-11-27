using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Areas.Maintainer.Models.ExampleTypes;

public class ExampleTypeDto
{
    public int ExampleTypeId { get; set; }
    public string ExampleTypeName { get; set; } = null!;
    public bool IsActive { get; set; }
}

public class ExampleTypeVM
{
    public int ExampleTypeId { get; set; }
    public string ExampleTypeName { get; set; } = null!;
}

public static class ExampleTypeDtoMapping
{
    public static readonly Expression<Func<ExampleType, ExampleTypeDto>> Projection =
        x => new ExampleTypeDto
        {
            ExampleTypeId = x.ExampleTypeId,
            ExampleTypeName = x.ExampleTypeName,
            IsActive = x.IsActive
        };

    public static IQueryable<ExampleTypeDto> ToExampleTypeDto(this IQueryable<ExampleType> exampleTypes) =>
        exampleTypes.Select(Projection);
}

public static class ExampleTypeVmMapping
{
    public static readonly Expression<Func<ExampleType, ExampleTypeVM>> Projection =
        x => new ExampleTypeVM
        {
            ExampleTypeId = x.ExampleTypeId,
            ExampleTypeName = x.ExampleTypeName
        };

    public static IQueryable<ExampleTypeVM> ToExampleTypeVm(this IQueryable<ExampleType> exampleTypes) =>
        exampleTypes.Select(Projection);
}
