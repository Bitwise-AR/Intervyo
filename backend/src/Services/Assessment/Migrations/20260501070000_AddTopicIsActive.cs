using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssessmentService.Migrations
{
    [Migration("20260501070000_AddTopicIsActive")]
    public partial class AddTopicIsActive : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.Topics', 'IsActive') IS NULL
                    ALTER TABLE dbo.Topics ADD IsActive bit NOT NULL CONSTRAINT DF_Topics_IsActive DEFAULT(1);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.Topics', 'IsActive') IS NOT NULL
                    ALTER TABLE dbo.Topics DROP COLUMN IsActive;
                """);
        }
    }
}
