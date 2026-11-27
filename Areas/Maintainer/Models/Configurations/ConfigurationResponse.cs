using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Areas.Maintainer.Models.Configurations;

public class ConfigurationDto
{
    public int ConfigurationId { get; set; }
    public string ConfigurationName { get; set; } = null!;
    public string ConfigurationValue { get; set; } = null!;
    public bool IsActive { get; set; }
}

public class ConfigurationVM
{
    public int ConfigurationId { get; set; }
    public string ConfigurationName { get; set; } = null!;
    public string ConfigurationValue { get; set; } = null!;
}

public static class ConfigurationDtoMapping
{
    public static readonly Expression<Func<Configuration, ConfigurationDto>> Projection =
        x => new ConfigurationDto
        {
            ConfigurationId = x.ConfigurationId,
            ConfigurationName = x.ConfigurationName,
            ConfigurationValue = x.ConfigurationValue,
            IsActive = x.IsActive
        };

    public static IQueryable<ConfigurationDto> ToConfigurationDto(this IQueryable<Configuration> configurations) =>
        configurations.Select(Projection);
}

public static class ConfigurationVmMapping
{
    public static readonly Expression<Func<Configuration, ConfigurationVM>> Projection =
        x => new ConfigurationVM
        {
            ConfigurationId = x.ConfigurationId,
            ConfigurationName = x.ConfigurationName,
            ConfigurationValue = x.ConfigurationValue
        };

    public static IQueryable<ConfigurationVM> ToConfigurationVm(this IQueryable<Configuration> configurations) =>
        configurations.Select(Projection);
}
