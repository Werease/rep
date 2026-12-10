using Anybyte.Models;
using System.Security.Cryptography;
using System.Text;

namespace Anybyte.Servises;

public static class CredentialFingerprint
{
    public static string For(User user, Guid? version) => Convert.ToHexString(SHA256.HashData(
        Encoding.UTF8.GetBytes($"{user.Id}\n{user.Email}\n{user.PasswordHash}\n{version}")));
}
