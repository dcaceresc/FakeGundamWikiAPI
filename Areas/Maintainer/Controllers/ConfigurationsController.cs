using FakeGundamWikiAPI.Areas.Maintainer.Models.Configurations;
using FakeGundamWikiAPI.Controllers;

namespace FakeGundamWikiAPI.Areas.Maintainer.Controllers;

[Area("Maintainer")]
[ApiExplorerSettings(IgnoreApi = true)]
[Route("Maintainer/[controller]")]
[Authorize(Roles = "Administrator")]
public class ConfigurationsController(ApplicationDbContext context) : BaseController
{
    private readonly ApplicationDbContext _context = context;

    public async Task<IActionResult> Index()
    {
        var configurations = await _context.Configurations
            .AsNoTracking()
            .ToConfigurationDto()
            .ToListAsync();

        return View(configurations);
    }

    [HttpGet("Create")]
    public IActionResult Create()
    {
        return View();
    }

    [HttpPost("Create")]
    [ValidateAntiForgeryToken]

    public async Task<IActionResult> Create(CreateConfigurationRequest model)
    {
        if (ModelState.IsValid)
        {
            var entity = Configuration.Create(model.ConfigurationName, model.ConfigurationValue);
            _context.Add(entity);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(model);
    }

    [HttpGet("Edit/{id}")]
    public IActionResult Edit(int id)
    {
        var entity = _context
            .Configurations
            .ToConfigurationVm()
            .FirstOrDefault(x => x.ConfigurationId == id);

        if (entity == null)
            return NotFound();

        return View(entity);
    }

    [HttpPost("Edit/{id}")]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(int id, UpdateConfigurationRequest model)
    {
        if (ModelState.IsValid)
        {
            var entity = await _context.Configurations.FindAsync(id);

            if (entity == null)
                return NotFound();

            entity.Update(model.ConfigurationName, model.ConfigurationValue);
            await _context.SaveChangesAsync();
            return RedirectToAction(nameof(Index));
        }
        return View(model);
    }

    [HttpGet("Toggle/{id}")]
    public async Task<IActionResult> Toggle(int id)
    {
        var entity = await _context.Configurations.FindAsync(id);

        if (entity == null)
            return NotFound();

        entity.ToggleActive();
        await _context.SaveChangesAsync();
        return RedirectToAction(nameof(Index));
    }

}
