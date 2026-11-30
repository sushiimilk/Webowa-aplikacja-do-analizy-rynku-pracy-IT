using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// Migracja bez zmian schematu, tylko dane slownika (SQL dopisany recznie; po ponownym
    /// wygenerowaniu migracji trzeba go przeniesc). Statystyki (docelowo tez analiza CV) licza tylko skille
    /// z kategoria Technology, a pierwszy slownik (AddSkillCategoryAndAliases) mial ich 19.
    /// Lista powstala z tagow, ktore faktycznie wystepuja w ofertach Remote OK, plus kilka popularnych
    /// technologii, ktore beda potrzebne do rozpoznawania ich w CV.
    /// Scalenie duplikatow (np. 'c sharp' -> 'c#') jest nieodwracalne: Down() nie przywroci
    /// usunietych skilli ani ich pierwotnych powiazan z ofertami i CV.
    /// </remarks>
    public partial class ExtendTechnologyDictionary : Migration
    {
        /// <summary>Nowe technologie. Jedyne zrodlo listy dla Up i Down.</summary>
        private const string TechnologyNames = @"
    ('java'), ('c#'), ('c++'), ('.net'), ('php'), ('ruby'), ('rust'), ('kotlin'), ('swift'), ('scala'),
    ('css'), ('angular'), ('vue'), ('django'), ('flask'), ('laravel'), ('spring'), ('flutter'),
    ('graphql'), ('linux'), ('nginx'), ('ansible'), ('terraform'), ('grafana'),
    ('aws'), ('gcp'), ('azure'),
    ('mysql'), ('mongodb'), ('redis'), ('nosql'),
    ('pytorch'), ('tensorflow')";

        /// <summary>Warianty zapisu spotykane w tagach Remote OK i w CV. Jedyne zrodlo listy dla Up i Down.</summary>
        private const string Aliases = @"
    ('c sharp', 'c#'), ('csharp', 'c#'),
    ('c plus plus', 'c++'), ('cpp', 'c++'),
    ('dot net', '.net'), ('dotnet', '.net'),
    ('vue.js', 'vue'), ('vuejs', 'vue'),
    ('mongo', 'mongodb'),
    ('amazon web services', 'aws'),
    ('google cloud', 'gcp'),
    ('microsoft azure', 'azure'),
    ('microsoft excel', 'excel'),
    ('artificial intelligence', 'ai')";

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // #1. nowe technologie: istniejace (zapisane przez ETL jako Other) dostaja kategorie, brakujace sa dodawane
            migrationBuilder.Sql($@"
UPDATE s SET Category = N'Technology'
FROM dbo.Skills s
JOIN (VALUES {TechnologyNames}) v (Name) ON v.Name = s.Name;

INSERT INTO dbo.Skills (Name, Category)
SELECT v.Name, N'Technology'
FROM (VALUES {TechnologyNames}) v (Name)
WHERE NOT EXISTS (SELECT 1 FROM dbo.Skills s WHERE s.Name = v.Name);
");

            // #2. aliasy: wariant zapisu -> skill docelowy
            migrationBuilder.Sql($@"
INSERT INTO dbo.SkillAliases (Alias, SkillId)
SELECT v.Alias, s.Id
FROM (VALUES {Aliases}) v (Alias, Canonical)
JOIN dbo.Skills s ON s.Name = v.Canonical
WHERE NOT EXISTS (SELECT 1 FROM dbo.SkillAliases a WHERE a.Alias = v.Alias);
");

            // #3. scalenie skilli, ktore wlasnie staly sie aliasami (np. 'c sharp' z ofert -> 'c#')
            migrationBuilder.Sql("EXEC dbo.usp_MergeSkillAliases;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql($@"
DELETE a
FROM dbo.SkillAliases a
JOIN (VALUES {Aliases}) v (Alias, Canonical) ON v.Alias = a.Alias;
");

            // Skilli nie usuwamy: czesc z nich byla w bazie przed migracja (dodana przez ETL),
            // a nieuzywany skill z kategoria Other niczemu nie szkodzi.
            migrationBuilder.Sql($@"
UPDATE s SET Category = N'Other'
FROM dbo.Skills s
JOIN (VALUES {TechnologyNames}) v (Name) ON v.Name = s.Name;
");
        }
    }
}
