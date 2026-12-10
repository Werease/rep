using Anybyte.Contracts;
using Anybyte.Interface;
using Anybyte.Models;
using Anybyte.Serialization;
namespace Anybyte.Mappings;
public sealed class ProjectMapper : IProjectMapper
{
    public ProjectResponse ToResponse(Project project, PublicUserResponse? seller, bool owner = false)
    {
        return new ProjectResponse
        {
            Id = project.Id,
            SellerId = project.SellerId,
            Title = project.Title,
            Tagline = project.Tagline,
            Description = project.Description,
            Price = project.Price,
            Category = project.Category,
            Stage = project.Stage,
            Stack = DataJson.Decode(project.StackJson, Array.Empty<string>()),
            Languages = DataJson.Decode(project.LanguagesJson, new Dictionary<string, decimal>()),
            Assets = DataJson.Decode(project.AssetsJson, Array.Empty<string>()),
            Screenshots = DataJson.Decode(project.ScreenshotsJson, Array.Empty<string>()),
            Cover = project.Cover,
            DemoUrl = project.DemoUrl,
            License = project.License,
            Dependencies = project.Dependencies,
            RightsConfirmed = project.RightsConfirmed,
            Source = project.Source,
            Repository = project.PrivateRepository && !owner ? null : project.Repository,
            PrivateRepository = project.PrivateRepository,
            CommitSha = owner ? project.CommitSha : null,
            Status = project.Status,
            Review = project.Review,
            ReviewReason = project.ReviewReason,
            Featured = project.Featured,
            Views = project.Views,
            AuditScore = project.AuditScore,
            AuditAt = project.AuditAt,
            AuditSummary = project.AuditSummary,
            CodeUpdatedAt = project.CodeUpdatedAt,
            CreatedAt = project.CreatedAt,
            UpdatedAt = project.UpdatedAt,
            Seller = seller
        };
    }
}
