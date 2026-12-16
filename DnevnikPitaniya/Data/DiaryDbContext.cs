using System.IO;
using System.Text.Json;
using Microsoft.EntityFrameworkCore;

namespace DnevnikPitaniya;

public sealed class DiaryDbContext : DbContext
{
    public DiaryDbContext() { }
    public DiaryDbContext(DbContextOptions<DiaryDbContext> options) : base(options) { }
    public DbSet<UserProfile> Profiles => Set<UserProfile>();
    public DbSet<ProductInfo> Products => Set<ProductInfo>();
    public DbSet<DiaryEntry> Entries => Set<DiaryEntry>();

    public DbSet<WeightMeasurement> Measurements => Set<WeightMeasurement>();
    protected override void OnConfiguring(DbContextOptionsBuilder options)
    {
        if (options.IsConfigured) return;
        using var settings = JsonDocument.Parse(File.ReadAllText(
            Path.Combine(AppContext.BaseDirectory, "database.json")));
        options.UseSqlServer(settings.RootElement.GetProperty("ConnectionString").GetString());
    }

    protected override void OnModelCreating(ModelBuilder model)
    {
        model.Entity<UserProfile>().Property(p => p.PasswordHash).HasMaxLength(512);
        model.Entity<ProductInfo>().Ignore(p => p.DisplayName);
        model.Entity<UserProfile>().Ignore(p => p.GoalText).Ignore(p => p.Calories)
            .Ignore(p => p.Protein).Ignore(p => p.Fat).Ignore(p => p.Carbs);
        model.Entity<DiaryEntry>().Ignore(e => e.Details).Ignore(e => e.CaloriesText);
        model.Entity<DiaryEntry>().HasOne<UserProfile>().WithMany()
            .HasForeignKey(e => e.UserProfileId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<DiaryEntry>().HasIndex(e => new { e.UserProfileId, e.Date });
        model.Entity<WeightMeasurement>().HasOne<UserProfile>().WithMany()
            .HasForeignKey(e => e.UserProfileId).OnDelete(DeleteBehavior.Cascade);
        model.Entity<WeightMeasurement>().HasIndex(e => new { e.UserProfileId, e.Date }).IsUnique();
        foreach (var entity in model.Model.GetEntityTypes())
            foreach (var property in entity.GetProperties())
                if (property.ClrType == typeof(decimal) || property.ClrType == typeof(decimal?))
                {
                    property.SetPrecision(18);
                    property.SetScale(4);
                }
    }
}
