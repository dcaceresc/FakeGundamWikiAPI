using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Areas.Security.Models.Roles;

public class RoleDto
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public bool IsActive { get; set; }
}

public class RoleVM
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class RoleDtoMapping
{
    public static readonly Expression<Func<Role, RoleDto>> Projection =
        x => new RoleDto
        {
            RoleId = x.RoleId,
            RoleName = x.RoleName,
            IsActive = x.IsActive
        };

    public static IQueryable<RoleDto> ToRoleDto(this IQueryable<Role> roles) =>
        roles.Select(Projection);
}

public static class RoleVmMapping
{
    public static readonly Expression<Func<Role, RoleVM>> Projection =
        x => new RoleVM
        {
            RoleId = x.RoleId,
            RoleName = x.RoleName,
            IsActive = x.IsActive
        };

    public static IQueryable<RoleVM> ToRoleVm(this IQueryable<Role> roles) =>
        roles.Select(Projection);
}
