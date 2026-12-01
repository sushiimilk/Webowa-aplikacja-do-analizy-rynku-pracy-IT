using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CleanupSkillDictionary : Migration
    {
        private const string GenericNames = @"('api'), ('microsoft')";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // golang -> go, stara nazwa zostaje jako alias
            migrationBuilder.Sql(@"
DELETE FROM dbo.SkillAliases WHERE Alias = N'go';

UPDATE dbo.Skills SET Name = N'go'
WHERE Name = N'golang'
  AND NOT EXISTS (SELECT 1 FROM dbo.Skills WHERE Name = N'go');

INSERT INTO dbo.SkillAliases (Alias, SkillId)
SELECT N'golang', s.Id
FROM dbo.Skills s
WHERE s.Name = N'go'
  AND NOT EXISTS (SELECT 1 FROM dbo.SkillAliases WHERE Alias = N'golang');
");

            // cloud -> cloud technologies, stara nazwa zostaje jako alias
            migrationBuilder.Sql(@"
UPDATE dbo.Skills SET Name = N'cloud technologies'
WHERE Name = N'cloud'
  AND NOT EXISTS (SELECT 1 FROM dbo.Skills WHERE Name = N'cloud technologies');

INSERT INTO dbo.SkillAliases (Alias, SkillId)
SELECT N'cloud', s.Id
FROM dbo.Skills s
WHERE s.Name = N'cloud technologies'
  AND NOT EXISTS (SELECT 1 FROM dbo.SkillAliases WHERE Alias = N'cloud');
");

            // api i microsoft to nie technologie tylko other
            migrationBuilder.Sql($@"
UPDATE s SET Category = N'Other'
FROM dbo.Skills s
JOIN (VALUES {GenericNames}) v (Name) ON v.Name = s.Name;
");

            migrationBuilder.Sql(@"
UPDATE dbo.Skills SET Category = N'Technology'
WHERE Name IN (N'go', N'cloud technologies');
");

            migrationBuilder.Sql("EXEC dbo.usp_MergeSkillAliases;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
UPDATE s SET Category = N'Technology'
FROM dbo.Skills s
JOIN (VALUES {GenericNames}) v (Name) ON v.Name = s.Name;
");

            migrationBuilder.Sql(@"
DELETE FROM dbo.SkillAliases WHERE Alias = N'cloud';
UPDATE dbo.Skills SET Name = N'cloud'
WHERE Name = N'cloud technologies'
  AND NOT EXISTS (SELECT 1 FROM dbo.Skills WHERE Name = N'cloud');
");

            migrationBuilder.Sql(@"
DELETE FROM dbo.SkillAliases WHERE Alias = N'golang';
UPDATE dbo.Skills SET Name = N'golang'
WHERE Name = N'go'
  AND NOT EXISTS (SELECT 1 FROM dbo.Skills WHERE Name = N'golang');

INSERT INTO dbo.SkillAliases (Alias, SkillId)
SELECT N'go', s.Id
FROM dbo.Skills s
WHERE s.Name = N'golang'
  AND NOT EXISTS (SELECT 1 FROM dbo.SkillAliases WHERE Alias = N'go');
");
        }
    }
}