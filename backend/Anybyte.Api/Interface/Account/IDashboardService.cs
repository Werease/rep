namespace Anybyte.Interface;
public interface IDashboardService
{
    Task<object> GetAsync();
    Task<object> GetActivityAsync();
    Task ReadNotificationsAsync();
}
