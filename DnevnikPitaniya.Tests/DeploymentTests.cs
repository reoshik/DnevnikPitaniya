using System.IO;
using System.Text.Json;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace DnevnikPitaniya.Tests;

public sealed class DeploymentTests
{
    [Fact(DisplayName = "Одиночный EXE использует встроенное подключение без database.json")]
    public void EmbeddedConfigurationWorksWithoutExternalFile()
    {
        WithConfiguration(null, () =>
        {
            using var db = new DiaryDbContext();
            var connection = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
            Assert.Equal(@"(localdb)\MSSQLLocalDB", connection.DataSource);
            Assert.Equal("DnevnikPitaniya", connection.InitialCatalog);
            Assert.True(connection.IntegratedSecurity);
        });
    }

    [Fact(DisplayName = "Внешний database.json имеет приоритет над встроенным подключением")]
    public void ExternalConfigurationTakesPriority()
    {
        const string connection = "Server=localhost;Database=DeploymentTestOnly;Trusted_Connection=True";
        WithConfiguration(JsonSerializer.Serialize(new { ConnectionString = connection }), () =>
        {
            using var db = new DiaryDbContext();
            var actual = new SqlConnectionStringBuilder(db.Database.GetConnectionString());
            Assert.Equal("localhost", actual.DataSource);
            Assert.Equal("DeploymentTestOnly", actual.InitialCatalog);
            Assert.True(actual.IntegratedSecurity);
        });
    }

    // Контекст только читает строку подключения: соединение с SQL не открывается.
    private static void WithConfiguration(string? json, Action check)
    {
        string path = Path.Combine(AppContext.BaseDirectory, "database.json");
        byte[]? original = File.Exists(path) ? File.ReadAllBytes(path) : null;
        try
        {
            if (json == null) File.Delete(path);
            else File.WriteAllText(path, json);
            check();
        }
        finally
        {
            if (original == null) File.Delete(path);
            else File.WriteAllBytes(path, original);
        }
    }
}
