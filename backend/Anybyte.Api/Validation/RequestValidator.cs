using Anybyte.Exceptions;
using System.ComponentModel.DataAnnotations;

namespace Anybyte.Validation;
public static class RequestValidator
{
    public static void Validate(object dto)
    {
        var results = new List<ValidationResult>();
        if (!Validator.TryValidateObject(dto, new ValidationContext(dto), results, true))
            throw new ApiException(400, "Проверьте обязательные поля, допустимые значения и ограничения длины.");
    }
}
