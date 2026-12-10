using Anybyte.Contracts;
using Anybyte.Models;
namespace Anybyte.Interface;

public interface IUserBanService
{
    Task ExpireDueAsync(CancellationToken ct = default);
    Task<BanResponse?> GetAsync(User user);
}
