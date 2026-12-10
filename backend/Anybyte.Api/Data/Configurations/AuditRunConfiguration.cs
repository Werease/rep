using Anybyte.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Anybyte.Data.Configurations;
public sealed class AuditRunConfiguration : IEntityTypeConfiguration<AuditRun>
{
    public void Configure(EntityTypeBuilder<AuditRun> entity)
    {
        entity.HasOne<Project>().WithMany().HasForeignKey(x => x.ProjectId);
    }
}
