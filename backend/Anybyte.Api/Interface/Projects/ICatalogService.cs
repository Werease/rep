using Anybyte.Contracts;
namespace Anybyte.Interface;
public interface ICatalogService
{
    Task<CatalogResponse> SearchAsync(CatalogQuery filters);
}
