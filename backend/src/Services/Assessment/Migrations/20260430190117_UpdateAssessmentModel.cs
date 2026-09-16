using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace AssessmentService.Migrations
{
    
    public partial class UpdateAssessmentModel : Migration
    {
        
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "Topics",
                type: "bit",
                nullable: false,
                defaultValue: true);
        }

        
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "Topics");
        }
    }
}
