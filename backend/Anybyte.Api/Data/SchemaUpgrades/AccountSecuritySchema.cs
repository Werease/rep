using Anybyte.Data;
using Microsoft.EntityFrameworkCore;

namespace Anybyte.Servises;

// Additive upgrade for existing EnsureCreated databases; no user data is replaced.
public static class AccountSecuritySchema
{
    public static Task ApplyAsync(AppDb db) => db.Database.ExecuteSqlRawAsync(db.Database.IsNpgsql()
        ? """
          CREATE TABLE IF NOT EXISTS "AccountSecurity" ("UserId" uuid PRIMARY KEY, "Version" uuid NOT NULL, "VerifiedEmail" text NULL);
          CREATE TABLE IF NOT EXISTS "EmailChallenges" (
            "Id" uuid PRIMARY KEY, "UserId" uuid NOT NULL, "Purpose" varchar(40) NOT NULL, "Email" varchar(254) NOT NULL,
            "CodeHash" text NOT NULL, "BrowserHash" text NOT NULL, "CredentialHash" text NOT NULL, "ProtectedPayload" text NULL,
            "CreatedAt" timestamptz NOT NULL, "ExpiresAt" timestamptz NOT NULL, "UsedAt" timestamptz NULL, "Attempts" integer NOT NULL);
          CREATE INDEX IF NOT EXISTS "IX_EmailChallenges_UserId_CreatedAt" ON "EmailChallenges" ("UserId", "CreatedAt");
          """
        : """
          CREATE TABLE IF NOT EXISTS "AccountSecurity" ("UserId" TEXT PRIMARY KEY, "Version" TEXT NOT NULL, "VerifiedEmail" TEXT NULL);
          CREATE TABLE IF NOT EXISTS "EmailChallenges" (
            "Id" TEXT PRIMARY KEY, "UserId" TEXT NOT NULL, "Purpose" TEXT NOT NULL, "Email" TEXT NOT NULL,
            "CodeHash" TEXT NOT NULL, "BrowserHash" TEXT NOT NULL, "CredentialHash" TEXT NOT NULL, "ProtectedPayload" TEXT NULL,
            "CreatedAt" TEXT NOT NULL, "ExpiresAt" TEXT NOT NULL, "UsedAt" TEXT NULL, "Attempts" INTEGER NOT NULL);
          CREATE INDEX IF NOT EXISTS "IX_EmailChallenges_UserId_CreatedAt" ON "EmailChallenges" ("UserId", "CreatedAt");
          """);
}
