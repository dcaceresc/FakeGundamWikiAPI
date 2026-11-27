using System.Linq.Expressions;

namespace FakeGundamWikiAPI.Areas.Security.Models.Users;

public class UserDto
{
    public int UserId { get; set; }
    public string UserName { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public List<string> Roles { get; set; } = null!;
    public bool IsActive { get; set; }
}


public class UserVM
{
    public int UserId { get; set; }
    public string UserName { get; set; } = null!;
    public string FirstName { get; set; } = null!;
    public string LastName { get; set; } = null!;
    public string Password { get; set; } = null!;
    public List<int> RoleIds { get; set; } = null!;
}

public static class UserDtoMapping
{
    public static readonly Expression<Func<User, UserDto>> Projection =
        x => new UserDto
        {
            UserId = x.UserId,
            UserName = x.UserName,
            FirstName = x.FirstName,
            LastName = x.LastName,
            Roles = x.UserRoles.Select(ur => ur.Role.RoleName).ToList(),
            IsActive = x.IsActive
        };

    public static IQueryable<UserDto> ToUserDto(this IQueryable<User> users) =>
        users.Select(Projection);
}

public static class UserVmMapping
{
    public static readonly Expression<Func<User, UserVM>> Projection =
        x => new UserVM
        {
            UserId = x.UserId,
            UserName = x.UserName,
            FirstName = x.FirstName,
            LastName = x.LastName,
            RoleIds = x.UserRoles.Select(ur => ur.RoleId).ToList()
        };

    public static IQueryable<UserVM> ToUserVm(this IQueryable<User> users) =>
        users.Select(Projection);
}
