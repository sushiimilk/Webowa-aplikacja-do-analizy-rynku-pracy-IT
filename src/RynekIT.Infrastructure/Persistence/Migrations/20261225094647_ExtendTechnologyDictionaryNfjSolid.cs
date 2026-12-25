using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RynekIT.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    /// <remarks>
    /// Migracja bez zmian schematu, tylko dane slownika (SQL dopisany recznie; po ponownym
    /// wygenerowaniu migracji trzeba go przeniesc). Poprzedni slownik powstal z tagow Remote OK,
    /// wiec technologie z No Fluff Jobs i SOLID.Jobs (np. 'spring boot', 'kafka') byly w Other
    /// i nie wchodzily do statystyk ani do analizy CV.
    /// Technology = konkretny jezyk, framework, baza, platforma lub narzedzie techniczne. W Other zostaja
    /// praktyki i metodyki (ci/cd, agile, etl), notacje (uml, bpmn), narzedzia do organizacji pracy
    /// (jira, confluence) i kompetencje miekkie. Wyjatek: siem, owasp i iam to nie pojedyncze narzedzia,
    /// ale bez nich oferty z cyberbezpieczenstwa prawie nie mialyby technologii.
    /// Scalenie duplikatow (np. 'oracle db' -> 'oracle') jest nieodwracalne: Down() nie przywroci
    /// usunietych skilli ani ich pierwotnych powiazan z ofertami i CV.
    /// </remarks>
    public partial class ExtendTechnologyDictionaryNfjSolid : Migration
    {
        /// <summary>Nowe technologie. Jedyne zrodlo listy dla Up i Down.</summary>
        private const string TechnologyNames = @"
    ('spring boot'), ('hibernate'), ('symfony'), ('asp.net'), ('fastapi'), ('next.js'), ('rxjs'),
    ('react native'), ('android'), ('ios'), ('swiftui'), ('objective-c'),
    ('rest api'), ('soap'), ('grpc'), ('kafka'), ('rabbitmq'),
    ('oracle'), ('sql server'), ('t-sql'), ('pl/sql'), ('elasticsearch'), ('cosmos db'),
    ('databricks'), ('spark'), ('pyspark'), ('snowflake'), ('bigquery'), ('airflow'), ('dbt'), ('hadoop'),
    ('delta lake'), ('azure data factory'), ('microsoft fabric'), ('ssis'), ('tableau'), ('looker'), ('dax'), ('sas'),
    ('pandas'), ('numpy'), ('scikit-learn'), ('langchain'), ('langgraph'),
    ('jenkins'), ('github actions'), ('azure devops'), ('argocd'), ('helm'), ('openshift'), ('bicep'),
    ('prometheus'), ('splunk'), ('kibana'), ('vmware'), ('azure functions'),
    ('bash'), ('powershell'), ('groovy'), ('delphi'), ('unix'), ('windows server'), ('active directory'),
    ('maven'), ('gradle'),
    ('selenium'), ('playwright'), ('cypress'), ('appium'), ('postman'), ('jmeter'), ('cucumber'),
    ('robot framework'), ('junit'), ('pytest'),
    ('sap'), ('abap'), ('salesforce'), ('apex'), ('servicenow'), ('sharepoint'), ('mulesoft'),
    ('power platform'), ('power automate'), ('power apps'), ('figma'),
    ('jpa'), ('spring cloud'), ('sqlalchemy'), ('hive'), ('firebase'), ('camunda'), ('uipath'), ('vba'),
    ('soapui'), ('xray'), ('cisco'), ('sccm'), ('intune'), ('cyberark'), ('symfonia'),
    ('openapi'), ('google analytics'), ('entra id'), ('siem'), ('owasp'), ('iam'), ('wireshark')";

        /// <summary>Warianty zapisu z ofert i z CV. Jedyne zrodlo listy dla Up i Down.</summary>
        private const string Aliases = @"
    ('rest', 'rest api'), ('api rest', 'rest api'), ('rest apis', 'rest api'), ('restapi', 'rest api'),
    ('restful', 'rest api'), ('restful api', 'rest api'),
    ('springboot', 'spring boot'), ('spring framework', 'spring'),
    ('.net core', '.net'), ('.net framework', '.net'), ('asp.net core', 'asp.net'),
    ('fast api', 'fastapi'), ('nextjs', 'next.js'), ('swift ui', 'swiftui'),
    ('oracle db', 'oracle'), ('oracle database', 'oracle'),
    ('ms sql server', 'sql server'), ('microsoft sql server', 'sql server'), ('mssql', 'sql server'), ('ms sql', 'sql server'),
    ('tsql', 't-sql'), ('pl sql', 'pl/sql'), ('plsql', 'pl/sql'),
    ('apache kafka', 'kafka'), ('apache spark', 'spark'), ('apache airflow', 'airflow'),
    ('azure databricks', 'databricks'), ('google bigquery', 'bigquery'), ('ms fabric', 'microsoft fabric'),
    ('azure cloud', 'azure'), ('ms excel', 'excel'), ('ms power bi', 'power bi'), ('microsoft power bi', 'power bi'),
    ('ms sharepoint', 'sharepoint'), ('argo cd', 'argocd'), ('html/css', 'html'),
    ('sap s/4hana', 'sap'), ('sap ecc', 'sap'), ('sap hcm', 'sap'), ('sap sd', 'sap'), ('sap mm', 'sap'),
    ('sap basis', 'sap'), ('sap btp', 'sap'), ('sap ariba', 'sap'), ('sapui5', 'sap'),
    ('aws s3', 'aws'), ('aws lambda', 'aws'), ('android sdk', 'android'), ('fabric', 'microsoft fabric'),
    ('php 7 i 8+', 'php'), ('ad', 'active directory'),
    ('cisco datacenter', 'cisco'), ('x-ray', 'xray'), ('aks', 'kubernetes'), ('aws eks', 'kubernetes'),
    ('rhel', 'linux'), ('red hat', 'linux'), ('debian', 'linux'), ('swagger', 'openapi'),
    ('ga4', 'google analytics'), ('azure ad', 'entra id'), ('azure active directory', 'entra id')";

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

            // #3. scalenie skilli, ktore wlasnie staly sie aliasami (np. 'oracle db' z ofert -> 'oracle')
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
