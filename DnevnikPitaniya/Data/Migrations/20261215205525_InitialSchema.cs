using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DnevnikPitaniya.Data.Migrations
{
    /// <inheritdoc />
    public partial class InitialSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Начальная миграция одновременно принимает базы старых версий EnsureCreated.
            // Никакие существующие строки и таблицы не удаляются.
            migrationBuilder.Sql("""
                IF OBJECT_ID(N'dbo.Profiles', N'U') IS NULL
                CREATE TABLE dbo.Profiles (
                    Id int IDENTITY NOT NULL CONSTRAINT PK_Profiles PRIMARY KEY,
                    Name nvarchar(max) NOT NULL, IsMale bit NOT NULL, Age int NOT NULL,
                    Height decimal(18,4) NOT NULL, Weight decimal(18,4) NOT NULL,
                    Activity int NOT NULL, Goal int NOT NULL, TargetWeight decimal(18,4) NULL,
                    CustomCalories decimal(18,4) NULL, CustomProtein decimal(18,4) NULL,
                    CustomFat decimal(18,4) NULL, CustomCarbs decimal(18,4) NULL);

                IF OBJECT_ID(N'dbo.Products', N'U') IS NULL
                CREATE TABLE dbo.Products (
                    Id int IDENTITY NOT NULL CONSTRAINT PK_Products PRIMARY KEY,
                    Name nvarchar(max) NOT NULL, Brand nvarchar(max) NOT NULL,
                    PhotoUrl nvarchar(max) NULL, Category nvarchar(max) NOT NULL,
                    Calories decimal(18,4) NOT NULL, Protein decimal(18,4) NOT NULL,
                    Fat decimal(18,4) NOT NULL, Carbs decimal(18,4) NOT NULL);

                IF OBJECT_ID(N'dbo.Entries', N'U') IS NULL
                CREATE TABLE dbo.Entries (
                    Id int IDENTITY NOT NULL CONSTRAINT PK_Entries PRIMARY KEY,
                    UserProfileId int NOT NULL, Date datetime2 NOT NULL,
                    Meal nvarchar(max) NOT NULL, Product nvarchar(max) NOT NULL,
                    Mass decimal(18,4) NOT NULL, Calories decimal(18,4) NOT NULL,
                    Protein decimal(18,4) NOT NULL, Fat decimal(18,4) NOT NULL,
                    Carbs decimal(18,4) NOT NULL,
                    CONSTRAINT FK_Entries_Profiles_UserProfileId FOREIGN KEY(UserProfileId)
                        REFERENCES dbo.Profiles(Id) ON DELETE CASCADE);

                IF OBJECT_ID(N'dbo.Measurements', N'U') IS NULL
                CREATE TABLE dbo.Measurements (
                    Id int IDENTITY NOT NULL CONSTRAINT PK_Measurements PRIMARY KEY,
                    UserProfileId int NOT NULL, Date datetime2 NOT NULL,
                    Weight decimal(18,4) NOT NULL,
                    CONSTRAINT FK_Measurements_Profiles_UserProfileId FOREIGN KEY(UserProfileId)
                        REFERENCES dbo.Profiles(Id) ON DELETE CASCADE);

                IF COL_LENGTH('dbo.Profiles', 'TargetWeight') IS NULL
                    ALTER TABLE dbo.Profiles ADD TargetWeight decimal(18,4) NULL;
                IF COL_LENGTH('dbo.Profiles', 'CustomCalories') IS NULL
                    ALTER TABLE dbo.Profiles ADD CustomCalories decimal(18,4) NULL;
                IF COL_LENGTH('dbo.Profiles', 'CustomProtein') IS NULL
                    ALTER TABLE dbo.Profiles ADD CustomProtein decimal(18,4) NULL;
                IF COL_LENGTH('dbo.Profiles', 'CustomFat') IS NULL
                    ALTER TABLE dbo.Profiles ADD CustomFat decimal(18,4) NULL;
                IF COL_LENGTH('dbo.Profiles', 'CustomCarbs') IS NULL
                    ALTER TABLE dbo.Profiles ADD CustomCarbs decimal(18,4) NULL;
                IF COL_LENGTH('dbo.Products', 'Category') IS NULL
                    ALTER TABLE dbo.Products ADD Category nvarchar(max) NOT NULL
                        CONSTRAINT DF_Products_Category DEFAULT N'Другое';
                """);
            // Отдельная команда: SQL Server должен увидеть добавленные выше столбцы.
            migrationBuilder.Sql("""
                ALTER TABLE dbo.Products ALTER COLUMN Category nvarchar(max) NOT NULL;
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Entries')
                               AND name = N'IX_Entries_UserProfileId_Date')
                    CREATE INDEX IX_Entries_UserProfileId_Date ON dbo.Entries(UserProfileId, Date);
                IF NOT EXISTS (SELECT 1 FROM sys.indexes WHERE object_id = OBJECT_ID(N'dbo.Measurements')
                               AND name = N'IX_Measurements_UserProfileId_Date')
                    CREATE UNIQUE INDEX IX_Measurements_UserProfileId_Date ON dbo.Measurements(UserProfileId, Date);
                """);
        }
        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            throw new NotSupportedException(
                "Откат начальной схемы запрещён: миграция могла принять существующую базу. Используйте резервную копию.");
        }
    }
}
