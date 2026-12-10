namespace Anybyte.Interface;
public interface IFavoritesService
{
    Task<object> GetAsync();
    Task<object> ToggleAsync(Guid id);
}
