namespace FakeGundamWikiAPI.Data;

public static class InitialiserExtensions
{
    public static async Task InitialiseDatabaseAsync(this WebApplication app)
    {
        using var scope = app.Services.CreateScope();

        var initialiser = scope.ServiceProvider.GetRequiredService<ApplicationDbContextInitialiser>();

        await initialiser.InitialiseAsync();

        await initialiser.SeedAsync();
    }
}


public class ApplicationDbContextInitialiser(
    ILogger<ApplicationDbContextInitialiser> logger,
    ApplicationDbContext context,
    AuthenticationService authenticationService,
    IConfiguration configuration,
    IHostEnvironment environment)
{
    private const string AdministratorRoleName = "Administrator";

    // Credentials for the local demo database only. They are documented in docs/net10-baseline.md
    // and are seeded exclusively in Development, or wherever a deployment configures its own
    // administrator through Seed:AdminUserName / Seed:AdminPassword.
    private const string DevelopmentAdministratorUserName = "admin";
    private const string DevelopmentAdministratorPassword = "admin123";

    private readonly ILogger<ApplicationDbContextInitialiser> _logger = logger;
    private readonly ApplicationDbContext _context = context;
    private readonly AuthenticationService _authenticationService = authenticationService;
    private readonly IConfiguration _configuration = configuration;
    private readonly IHostEnvironment _environment = environment;



    public async Task InitialiseAsync()
    {
        try
        {
            await _context.Database.MigrateAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Se produjo un error al realizar la migración de la base de datos.");
            throw;
        }
    }

    public async Task SeedAsync()
    {
        try
        {
            await TrySeedAsync();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Se produjo un error al inicializar la base de datos.");
            throw;
        }
    }

    public async Task TrySeedAsync()
    {
        var administratorRole = await SeedRoleAsync(AdministratorRoleName);

        await SeedAdministratorAsync(administratorRole);

        await SeedConfiguration("SiteStatus", "true");
        await SeedConfiguration("SiteURL", "https://fakegundamwikiapi.onrender.com/");


        await _context.SaveChangesAsync();
    }

    private async Task<Role> SeedRoleAsync(string roleName)
    {
        var role = await _context.Roles.SingleOrDefaultAsync(x => x.RoleName == roleName);

        if (role != null)
            return role;

        role = Role.Create(roleName);

        await _context.Roles.AddAsync(role);

        // RoleId is assigned by the database, and the role assignment needs it.
        await _context.SaveChangesAsync();

        return role;
    }

    /// <summary>
    /// Seeds the administrator only where its password comes from a known source: the documented
    /// demo credentials in Development, or the deployment configuration anywhere else. Never log
    /// the password.
    /// </summary>
    private async Task SeedAdministratorAsync(Role administratorRole)
    {
        var configuredPassword = _configuration["Seed:AdminPassword"];
        var configuredUserName = _configuration["Seed:AdminUserName"];
        var configured = !string.IsNullOrWhiteSpace(configuredPassword);

        if (!configured && !_environment.IsDevelopment())
        {
            _logger.LogInformation(
                "No se creó el administrador: fuera de Development requiere Seed:AdminPassword.");
            return;
        }

        var userName = string.IsNullOrWhiteSpace(configuredUserName)
            ? DevelopmentAdministratorUserName
            : configuredUserName;
        var password = configured ? configuredPassword! : DevelopmentAdministratorPassword;

        await SeedUserAsync(userName, "User", "Administrator", password, administratorRole.RoleId);
    }

    /// <summary>
    /// Creates the administrator when it is missing, and otherwise only restores the role
    /// assignment it may have lost. An existing account keeps its stored names and password.
    /// Every branch logs what it actually did, so a restart that changed nothing says so.
    /// </summary>
    private async Task SeedUserAsync(string userName, string firstName, string lastName, string password, int roleId)
    {
        var existing = await _context.Users.SingleOrDefaultAsync(x => x.UserName == userName);

        if (existing is null)
        {
            // Seed the same hash the login endpoints verify, never the raw password.
            var user = User.Create(userName, firstName, lastName, _authenticationService.HashPassword(password));

            await _context.Users.AddAsync(user);

            // UserId is assigned by the database, and the role assignment needs it.
            await _context.SaveChangesAsync();

            await _context.UserRoles.AddAsync(user.AssignRole(roleId));

            _logger.LogInformation("Se creó el administrador {UserName} con su rol. Configure Seed:AdminPassword para cambiarlo.",
                userName);
            return;
        }

        if (await _context.UserRoles.AnyAsync(x => x.UserId == existing.UserId && x.RoleId == roleId))
        {
            _logger.LogInformation("El administrador {UserName} ya existía con su rol: no se modificó.", userName);
            return;
        }

        await _context.UserRoles.AddAsync(existing.AssignRole(roleId));

        _logger.LogInformation("El administrador {UserName} ya existía sin su rol: se le asignó el rol, el resto de la cuenta quedó igual.",
            userName);
    }

    private async Task SeedConfiguration(string configurationName, string configurationValue)
    {
        if (!_context.Configurations.Any(x => x.ConfigurationName == configurationName))
        {
            var configuration = Data.Entities.Configuration.Create(configurationName, configurationValue);
            await _context.Configurations.AddAsync(configuration);
        }
    }

}