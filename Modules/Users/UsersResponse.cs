using System.Linq.Expressions;
using FakeGundamWikiAPI.Modules.Roles;

namespace FakeGundamWikiAPI.Modules.Users;

public class UserResponse : AuditableEntity
{
    public int UserId { get; set; }
    public string UserName { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    // Kept because the published contract serializes this key. It has no source in
    // User (which stores HashPassword) and must never be populated: leaving it null is
    // the historical behavior and avoids exposing password hashes.
    public string Password { get; set; } = null!;
    public IList<RoleResponse> Roles { get; set; } = null!;
    public bool IsActive { get; set; }
}

public static class UserResponseMapping
{
    public static readonly Expression<Func<User, UserResponse>> Projection =
        x => new UserResponse
        {
            UserId = x.UserId,
            UserName = x.UserName,
            FirstName = x.FirstName,
            LastName = x.LastName,
            Roles = x.UserRoles.Select(ur => new RoleResponse
            {
                RoleId = ur.RoleId,
                RoleName = ur.Role.RoleName,
                IsActive = ur.Role.IsActive,
                Created = ur.Role.Created,
                CreatedBy = ur.Role.CreatedBy,
                LastModified = ur.Role.LastModified,
                LastModifiedBy = ur.Role.LastModifiedBy
            }).ToList(),
            IsActive = x.IsActive,
            Created = x.Created,
            CreatedBy = x.CreatedBy,
            LastModified = x.LastModified,
            LastModifiedBy = x.LastModifiedBy
        };

    public static IQueryable<UserResponse> ToUserResponse(this IQueryable<User> users) =>
        users.Select(Projection);
}
