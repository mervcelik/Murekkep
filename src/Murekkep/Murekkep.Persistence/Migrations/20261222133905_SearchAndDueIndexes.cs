using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Murekkep.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class SearchAndDueIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "SearchText",
                table: "InvoiceLines",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                collation: "Latin1_General_100_BIN2",
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500);

            migrationBuilder.CreateIndex(
                name: "IX_CariTransactions_CompanyId_DueDate",
                table: "CariTransactions",
                columns: new[] { "CompanyId", "DueDate" },
                filter: "[DueDate] IS NOT NULL AND [DeletedAt] IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_CariTransactions_CompanyId_DueDate",
                table: "CariTransactions");

            migrationBuilder.AlterColumn<string>(
                name: "SearchText",
                table: "InvoiceLines",
                type: "nvarchar(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "nvarchar(500)",
                oldMaxLength: 500,
                oldCollation: "Latin1_General_100_BIN2");
        }
    }
}
