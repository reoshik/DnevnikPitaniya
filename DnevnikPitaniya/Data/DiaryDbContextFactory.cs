using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
namespace DnevnikPitaniya;

// Создание миграций не требует подключения к пользовательской базе.
public sealed class DiaryDbContextFactory : IDesignTimeDbContextFactory<DiaryDbContext>
{
    public DiaryDbContext CreateDbContext(string[] args) =>
        new(new DbContextOptionsBuilder<DiaryDbContext>()
            .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=DnevnikPitaniya;Trusted_Connection=True;TrustServerCertificate=True")
            .Options);
}
