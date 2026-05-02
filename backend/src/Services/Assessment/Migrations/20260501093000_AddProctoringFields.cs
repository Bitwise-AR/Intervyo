using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssessmentService.Migrations
{
    [Migration("20260501093000_AddProctoringFields")]
    public partial class AddProctoringFields : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.QuizAttempts', 'AutoSubmittedByProctor') IS NULL
                    ALTER TABLE dbo.QuizAttempts ADD AutoSubmittedByProctor bit NOT NULL CONSTRAINT DF_QuizAttempts_AutoSubmittedByProctor DEFAULT(0);

                IF COL_LENGTH('dbo.QuizAttempts', 'ProctorNotes') IS NULL
                    ALTER TABLE dbo.QuizAttempts ADD ProctorNotes nvarchar(1000) NOT NULL CONSTRAINT DF_QuizAttempts_ProctorNotes DEFAULT('');

                IF COL_LENGTH('dbo.QuizAttempts', 'ProctorWarnings') IS NULL
                    ALTER TABLE dbo.QuizAttempts ADD ProctorWarnings int NOT NULL CONSTRAINT DF_QuizAttempts_ProctorWarnings DEFAULT(0);
                """);
        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                IF COL_LENGTH('dbo.QuizAttempts', 'AutoSubmittedByProctor') IS NOT NULL
                    ALTER TABLE dbo.QuizAttempts DROP COLUMN AutoSubmittedByProctor;

                IF COL_LENGTH('dbo.QuizAttempts', 'ProctorNotes') IS NOT NULL
                    ALTER TABLE dbo.QuizAttempts DROP COLUMN ProctorNotes;

                IF COL_LENGTH('dbo.QuizAttempts', 'ProctorWarnings') IS NOT NULL
                    ALTER TABLE dbo.QuizAttempts DROP COLUMN ProctorWarnings;
                """);
        }
    }
}
