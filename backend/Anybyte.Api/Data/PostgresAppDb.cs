using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Anybyte.Data;
public class PostgresAppDb(DbContextOptions<PostgresAppDb> options) : AppDb(options)
{
}
public sealed class PostgresAppDbDesignFactory : IDesignTimeDbContextFactory<PostgresAppDb>
{
    public PostgresAppDb CreateDbContext(string[] args) => new(new DbContextOptionsBuilder<PostgresAppDb>()
        .UseNpgsql("Host=localhost;Database=anybyte_design;Username=design").Options);
}
