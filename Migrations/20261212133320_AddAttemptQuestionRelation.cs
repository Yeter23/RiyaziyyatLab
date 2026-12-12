using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace RiyaziyyatLab.Migrations
{
    /// <inheritdoc />
    public partial class AddAttemptQuestionRelation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // SQLite üçün tranzaksiyanı söndür
            migrationBuilder.Sql("PRAGMA foreign_keys = 0;", suppressTransaction: true);

            // Mövcud miqrasiya əməliyyatları
            migrationBuilder.CreateIndex(
                name: "IX_Attempts_QuestionId",
                table: "Attempts",
                column: "QuestionId");

            migrationBuilder.AddForeignKey(
                name: "FK_Attempts_Questions_QuestionId",
                table: "Attempts",
                column: "QuestionId",
                principalTable: "Questions",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);

            // Tranzaksiyanı yenidən aktivləşdir
            migrationBuilder.Sql("PRAGMA foreign_keys = 1;", suppressTransaction: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_Attempts_Questions_QuestionId",
                table: "Attempts");

            migrationBuilder.DropIndex(
                name: "IX_Attempts_QuestionId",
                table: "Attempts");
        }
    }
}
