using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable
namespace DnevnikPitaniya.Data.Migrations;

public partial class ProfilePasswords : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        IF COL_LENGTH('dbo.Profiles', 'PasswordHash') IS NULL
            ALTER TABLE dbo.Profiles ADD PasswordHash nvarchar(512) NULL;
        """);
    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.DropColumn(name: "PasswordHash", table: "Profiles");
}
