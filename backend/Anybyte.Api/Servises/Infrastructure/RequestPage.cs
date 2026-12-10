using Anybyte.Contracts;
using Anybyte.Exceptions;
using Anybyte.Validation;
namespace Anybyte.Servises;
public static class RequestPage
{
    public static PageQuery Read(HttpContext? context, string prefix = "")
    {
        var query = context?.Request.Query;
        int Number(string name, int fallback)
        {
            var text = query?[prefix + name].ToString();
            if (string.IsNullOrEmpty(text)) return fallback;
            return int.TryParse(text, out var n) ? n : throw new ApiException(400, "Некорректные параметры страницы.");
        }
        var page = new PageQuery { Page = Number("page", 1), Size = Number("size", 50), Q = query?[prefix + "q"].ToString() };
        RequestValidator.Validate(page);
        return page;
    }
    public static void Headers(HttpContext? context, PageQuery page, int total, string prefix = "")
    {
        if (context == null) return;
        var name = prefix.Length == 0 ? "" : prefix.TrimEnd('-') + "-";
        context.Response.Headers["X-" + name + "Total-Count"] = total.ToString(System.Globalization.CultureInfo.InvariantCulture);
        context.Response.Headers["X-" + name + "Has-More"] = ((long)page.Offset + page.Size < total).ToString().ToLowerInvariant();
        context.Response.Headers["X-" + name + "Page"] = page.Page.ToString(System.Globalization.CultureInfo.InvariantCulture);
        context.Response.Headers.CacheControl = "no-store";
    }
}
