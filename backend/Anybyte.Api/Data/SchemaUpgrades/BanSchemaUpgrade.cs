using Anybyte.Data;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;

// This MVP uses EnsureCreated. Upgrade existing databases without rebuilding existing tables.
public static class BanSchemaUpgrade
{
    public static Task ApplyAsync(AppDb db) => db.Database.ExecuteSqlRawAsync(db.Database.IsNpgsql()
        ? """
          CREATE TABLE IF NOT EXISTS "UserBans" (
            "UserId" uuid PRIMARY KEY, "Reason" character varying(2000) NOT NULL,
            "StartedAt" timestamp with time zone NOT NULL, "Until" timestamp with time zone NULL
          );
          """
        : """
          CREATE TABLE IF NOT EXISTS "UserBans" (
            "UserId" TEXT NOT NULL CONSTRAINT "PK_UserBans" PRIMARY KEY,
            "Reason" TEXT NOT NULL, "StartedAt" TEXT NOT NULL, "Until" TEXT NULL
          );
          """);
}
