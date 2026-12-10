namespace Anybyte.Interface;
public interface IUsersService
{
    Task<object?> GetAsync(Guid id);
    Task<object> ToggleBlockAsync(Guid id);
}
