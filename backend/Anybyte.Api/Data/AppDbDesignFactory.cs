using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Anybyte.Data;

// Design-time operations never load local credentials or initialize the application.
public sealed class AppDbDesignFactory : IDesignTimeDbContextFactory<AppDb>
{
    public AppDb CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDb>();
        options.UseSqlite("Data Source=anybyte-design.db");
        return new AppDb(options.Options);
    }
}
