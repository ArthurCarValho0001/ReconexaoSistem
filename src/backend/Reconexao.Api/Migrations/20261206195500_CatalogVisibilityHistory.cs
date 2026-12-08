using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace Reconexao.Api.Migrations;

[DbContext(typeof(FoundationDbContext))]
[Migration("20261206195500_CatalogVisibilityHistory")]
public sealed class CatalogVisibilityHistory : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE "CatalogVisibilityHistory" (
            "Id" bigint GENERATED ALWAYS AS IDENTITY PRIMARY KEY,
            "Kind" text NOT NULL, "ItemId" uuid NOT NULL, "ModuleId" uuid,
            "Level" integer, "Published" boolean NOT NULL, "Since" timestamptz NOT NULL DEFAULT clock_timestamp()
        );
        CREATE INDEX "IX_CatalogVisibilityHistory_Item" ON "CatalogVisibilityHistory"
            ("Kind", "ItemId", "Since" DESC, "Id" DESC);
        CREATE FUNCTION reconexao_module_visibility() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            INSERT INTO "CatalogVisibilityHistory" ("Kind", "ItemId", "Level", "Published")
                VALUES ('module', NEW."Id", NEW."Level", NEW."Published");
            RETURN NEW;
        END;
        $$;
        CREATE FUNCTION reconexao_lesson_visibility() RETURNS trigger LANGUAGE plpgsql AS $$
        BEGIN
            INSERT INTO "CatalogVisibilityHistory" ("Kind", "ItemId", "ModuleId", "Published")
                VALUES ('lesson', NEW."Id", NEW."ModuleId", NEW."Published" AND NOT NEW."Archived");
            RETURN NEW;
        END;
        $$;
        CREATE TRIGGER catalog_module_visibility AFTER INSERT OR UPDATE OF "Level", "Published" ON "CourseModule"
            FOR EACH ROW EXECUTE FUNCTION reconexao_module_visibility();
        CREATE TRIGGER catalog_lesson_visibility AFTER INSERT OR UPDATE OF "ModuleId", "Published", "Archived" ON "CourseLesson"
            FOR EACH ROW EXECUTE FUNCTION reconexao_lesson_visibility();
        INSERT INTO "CatalogVisibilityHistory" ("Kind", "ItemId", "Level", "Published")
            SELECT 'module', "Id", "Level", "Published" FROM "CourseModule";
        INSERT INTO "CatalogVisibilityHistory" ("Kind", "ItemId", "ModuleId", "Published")
            SELECT 'lesson', "Id", "ModuleId", "Published" AND NOT "Archived" FROM "CourseLesson";
        """);

    protected override void Down(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        DROP TRIGGER catalog_module_visibility ON "CourseModule";
        DROP TRIGGER catalog_lesson_visibility ON "CourseLesson";
        DROP FUNCTION reconexao_module_visibility();
        DROP FUNCTION reconexao_lesson_visibility();
        DROP TABLE "CatalogVisibilityHistory";
        """);
}
