using System.IO;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace DnevnikPitaniya;

public sealed class DiaryDbContext : DbContext
{
    public DbSet<UserProfile> Profiles => Set<UserProfile>();
    public DbSet<ProductInfo> Products => Set<ProductInfo>();
    public DbSet<DiaryEntry> Entries => Set<DiaryEntry>();

    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        using var settings = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "database.json")));
        options.UseSqlServer(settings.RootElement.GetProperty("ConnectionString").GetString());
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<UserProfile>().Ignore(p => p.GoalText).Ignore(p => p.Calories)
            .Ignore(p => p.Protein).Ignore(p => p.Fat).Ignore(p => p.Carbs);
        model.Entity<DiaryEntry>().Ignore(e => e.Details).Ignore(e => e.CaloriesText);
        model.Entity<DiaryEntry>().HasOne<UserProfile>().WithMany()
            .HasForeignKey(e => e.UserProfileId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<DiaryEntry>().HasIndex(e => new { e.UserProfileId, e.Date });
        foreach (var entity in model.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                {
                    property.SetPrecision(18);
                    property.SetScale(4);
                }
    }
}
