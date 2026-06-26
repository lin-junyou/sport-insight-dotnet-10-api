using Microsoft.AspNetCore.Identity;

namespace SportInsight.Core.Entities;

public class ApplicationRole : IdentityRole<Guid>
{
    public ApplicationRole() { }

    public ApplicationRole(string roleName)
        : base(roleName) { }
}

public static class RoleNames
{
    public const string Admin = "Admin";
    public const string Editor = "Editor";
    public const string Reader = "Reader";

    public static readonly string[] All = { Admin, Editor, Reader };
}
