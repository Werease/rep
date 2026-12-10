using Anybyte.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Anybyte.Data.Configurations;
public sealed class FavoriteConfiguration : IEntityTypeConfiguration<Favorite>
{
    public void Configure(EntityTypeBuilder<Favorite> entity)
    {
        entity.HasOne<User>().WithMany().HasForeignKey(x => x.UserId);
        entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId);
    }
}
