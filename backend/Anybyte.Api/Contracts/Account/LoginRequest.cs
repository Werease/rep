using System.ComponentModel.DataAnnotations;

namespace Anybyte.Contracts;
public record LoginRequest(string Email, string Password);
