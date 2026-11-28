using FakeGundamWikiAPI.Areas.Maintainer.Models.Examples;

namespace FakeGundamWikiAPI.Models;

public class ExampleCodeViewModel
{
    private ExampleCodeViewModel(string id, IList<ExampleDto> examples)
    {
        // A fresh database seeds no examples, so a missing entry must not break the page.
        var example = examples.FirstOrDefault(x => x.ExampleName == id);

        Id = id;
        Code = example?.ExampleCode ?? string.Empty;
        JsonResponse = example?.ExampleResult;
    }


    public string Id { get; private set; } = null!;
    public string Code { get; private set; } = null!;
    public string? JsonResponse { get; private set; }


    public static ExampleCodeViewModel Create(string id, IList<ExampleDto> examples)
    {
        return new ExampleCodeViewModel(id, examples);
    }
}
