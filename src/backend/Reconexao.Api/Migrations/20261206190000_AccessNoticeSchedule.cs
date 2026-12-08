using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Reconexao.Api.Migrations;

[DbContext(typeof(FoundationDbContext))]
[Migration("20261206190000_AccessNoticeSchedule")]
public sealed class AccessNoticeSchedule : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            CREATE TABLE "AccessNoticeSchedule" (
                "GrantId" uuid NOT NULL REFERENCES "LearningGrants" ("Id") ON DELETE CASCADE,
                "Kind" text NOT NULL CHECK ("Kind" IN ('expires_soon', 'expired')),
                "DueAt" timestamptz NOT NULL,
                PRIMARY KEY ("GrantId", "Kind")
            );
            CREATE INDEX "IX_AccessNoticeSchedule_DueAt" ON "AccessNoticeSchedule" ("DueAt");

            CREATE FUNCTION reconexao_access_notice_dates(period_end timestamptz)
            RETURNS TABLE(kind text, due_at timestamptz) LANGUAGE sql STABLE AS $$
                VALUES ('expires_soon', (((period_end AT TIME ZONE 'America/Sao_Paulo')::date - 60)::timestamp
                    AT TIME ZONE 'America/Sao_Paulo')), ('expired', period_end)
            $$;

            CREATE FUNCTION reconexao_schedule_access_notices() RETURNS trigger LANGUAGE plpgsql AS $$
            BEGIN
                IF NEW."RevokedAt" IS NOT NULL THEN
                    DELETE FROM "AccessNoticeSchedule" WHERE "GrantId" = NEW."Id";
                ELSE
                    INSERT INTO "AccessNoticeSchedule" ("GrantId", "Kind", "DueAt")
                    SELECT NEW."Id", kind, due_at FROM reconexao_access_notice_dates(NEW."EndsAt")
                    ON CONFLICT ("GrantId", "Kind") DO UPDATE SET "DueAt" = EXCLUDED."DueAt";
                END IF;
                RETURN NEW;
            END;
            $$;
            CREATE TRIGGER schedule_access_notices AFTER INSERT OR UPDATE OF "EndsAt", "RevokedAt"
            ON "LearningGrants" FOR EACH ROW EXECUTE FUNCTION reconexao_schedule_access_notices();

            INSERT INTO "AccessNoticeSchedule" ("GrantId", "Kind", "DueAt")
            SELECT g."Id", d.kind, d.due_at FROM "LearningGrants" g
            CROSS JOIN LATERAL reconexao_access_notice_dates(g."EndsAt") d
            WHERE g."RevokedAt" IS NULL;
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            DROP TRIGGER schedule_access_notices ON "LearningGrants";
            DROP FUNCTION reconexao_schedule_access_notices();
            DROP FUNCTION reconexao_access_notice_dates(timestamptz);
            DROP TABLE "AccessNoticeSchedule";
            """);
    }
}
