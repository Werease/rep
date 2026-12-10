using System.ComponentModel.DataAnnotations;
namespace Anybyte.Contracts;
public sealed class EmailCodeRequest
{
    [Required, RegularExpression("^[0-9]{6}$")] public string Code { get; set; } = "";
}
