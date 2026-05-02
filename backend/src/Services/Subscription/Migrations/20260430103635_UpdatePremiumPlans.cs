using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace SubscriptionService.Migrations
{
    /// <inheritdoc />
    public partial class UpdatePremiumPlans : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444444"),
                columns: new[] { "DurationDays", "Name", "Price", "StripePriceId" },
                values: new object[] { 30, "Premium Monthly", 499m, "price_mock_premium_monthly" });

            migrationBuilder.InsertData(
                table: "Plans",
                columns: new[] { "Id", "DurationDays", "Features", "Name", "Price", "StripePriceId" },
                values: new object[] { new Guid("55555555-5555-5555-5555-555555555555"), 365, "[\"Unlimited assessments\",\"Mock interviews\",\"Detailed analytics\",\"Priority support\"]", "Premium Yearly", 4999m, "price_mock_premium_yearly" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DeleteData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: new Guid("55555555-5555-5555-5555-555555555555"));

            migrationBuilder.UpdateData(
                table: "Plans",
                keyColumn: "Id",
                keyValue: new Guid("44444444-4444-4444-4444-444444444444"),
                columns: new[] { "DurationDays", "Name", "Price", "StripePriceId" },
                values: new object[] { 365, "Premium", 999m, "price_mock_premium_123" });
        }
    }
}
