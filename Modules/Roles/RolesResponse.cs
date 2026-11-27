using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Modules.Roles;

public class RoleResponse : AuditableEntity
{
    public int RoleId { get; set; }
    public string RoleName { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class RoleResponseMapping
{
    public static readonly Expression<Func<Role, RoleResponse>> Projection =
        x => new RoleResponse
        {
            RoleId = x.RoleId,
            RoleName = x.RoleName,
            IsActive = x.IsActive,
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<RoleResponse> ToRoleResponse(this IQueryable<Role> roles) =>
        roles.Select(Projection);
}
