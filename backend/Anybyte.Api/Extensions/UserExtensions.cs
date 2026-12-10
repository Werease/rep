using Anybyte.Models;
namespace Anybyte.Extensions;
public static class UserExtensions
{
    public static bool Staff(this User user) => user.Role is "Owner" or "Admin" or "Moderator";
    public static bool Administrator(this User user) => user.Role is "Owner" or "Admin";
}
