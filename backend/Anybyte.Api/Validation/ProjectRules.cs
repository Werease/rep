using Anybyte.Contracts;
using Anybyte.Exceptions;
using Anybyte.Models;
using Anybyte.Serialization;
namespace Anybyte.Validation;
public static class ProjectRules
{
    public static bool SafeUrl(string? url) => string.IsNullOrWhiteSpace(url) || (Uri.TryCreate(url, UriKind.Absolute, out var user) && user.Scheme == "https" && string.IsNullOrEmpty(user.UserInfo));
    public static string[] Categories = ["SaaS", "Инструменты", "E-commerce", "Мобильные приложения", "ИИ и ML", "Боты", "Библиотеки"];
    public static string[] Stages = ["Идея", "Прототип", "MVP", "Готовый продукт"];
    public static void Apply(Project project, ListingRequest request)
    {
        RequestValidator.Validate(request);
        if (!Categories.Contains(request.Category) || !Stages.Contains(request.Stage))
            throw new ApiException(400, "Неизвестная категория или стадия");
        if (!SafeUrl(request.DemoUrl))
            throw new ApiException(400, "Демо должно быть HTTPS-ссылкой");
        if (request.Assets.Length > 15 || request.Assets.Any(x => x.Length > 100) || request.License.Length > 500 || request.Dependencies.Length > 3000 || request.Screenshots.Length > 8)
            throw new ApiException(400, "Превышен лимит данных");
        project.Title = request.Title.Trim();
        project.Tagline = request.Tagline.Trim();
        project.Description = request.Description.Trim();
        project.Price = request.Price;
        project.Category = request.Category;
        project.Stage = request.Stage;
        project.AssetsJson = DataJson.Encode(request.Assets);
        project.License = request.License;
        project.Dependencies = request.Dependencies;
        project.RightsConfirmed = request.RightsConfirmed;
        project.Cover = request.Cover;
        project.ScreenshotsJson = DataJson.Encode(request.Screenshots);
        project.DemoUrl = request.DemoUrl;
        project.UpdatedAt = DateTime.UtcNow;
    }
}
