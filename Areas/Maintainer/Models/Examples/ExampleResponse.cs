using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Areas.Maintainer.Models.Examples;

public class ExampleDto
{
    public int ExampleId { get; set; }
    public string ExampleName { get; set; } = null!;
    public string ExampleCode { get; set; } = null!;
    public string? ExampleResult { get; set; }
    public string ExampleTypeName { get; set; } = null!;
    public bool IsActive { get; set; }
}


public class ExampleVM
{
    public int ExampleId { get; set; }
    public string ExampleName { get; set; } = null!;
    public string ExampleCode { get; set; } = null!;
    public string? ExampleResult { get; set; }
    public int ExampleTypeId { get; set; }
}

public static class ExampleDtoMapping
{
    public static readonly Expression<Func<Example, ExampleDto>> Projection =
        x => new ExampleDto
        {
            ExampleId = x.ExampleId,
            ExampleName = x.ExampleName,
            ExampleCode = x.ExampleCode,
            ExampleResult = x.ExampleResult,
            ExampleTypeName = x.ExampleType.ExampleTypeName,
            IsActive = x.IsActive
        };

    public static IQueryable<ExampleDto> ToExampleDto(this IQueryable<Example> examples) =>
        examples.Select(Projection);
}

public static class ExampleVmMapping
{
    public static readonly Expression<Func<Example, ExampleVM>> Projection =
        x => new ExampleVM
        {
            ExampleId = x.ExampleId,
            ExampleName = x.ExampleName,
            ExampleCode = x.ExampleCode,
            ExampleResult = x.ExampleResult,
            ExampleTypeId = x.ExampleTypeId
        };

    public static IQueryable<ExampleVM> ToExampleVm(this IQueryable<Example> examples) =>
        examples.Select(Projection);
}
