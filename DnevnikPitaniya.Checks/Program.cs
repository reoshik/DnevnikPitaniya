using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using DnevnikPitaniya;
using System.IO;

if (args.Contains("--online-only"))
{
    try { await OnlineApiChecks.RunAsync(); }
    catch (Exception ex) { Console.Error.WriteLine(ex); Environment.ExitCode = 1; }
    return;
}
using var energyScope = new TestEnergyScope();
int passed = 0;
void Equal(decimal actual, decimal expected, string name)
{
    if (actual != expected) throw new Exception($"{name}: expected {expected}, got {actual}");
    Console.WriteLine("PASS " + name); passed++;
}
void Reject(Action action, string name)
{
    try { action(); }
    catch (Exception ex) when (ex is InvalidDataException or ArgumentOutOfRangeException)
    { Console.WriteLine("PASS " + name); passed++; return; }
    throw new Exception(name + ": invalid data accepted");
}
var profile = new UserProfile { IsMale = true, Age = 30, Height = 180, Weight = 80, Activity = 0, Goal = 1 };
Equal(profile.Calories, 2136m, "male maintenance");
profile.IsMale = false;
Equal(profile.Calories, 1937m, "female maintenance rounding");
profile.IsMale = true; profile.Goal = 0;
Equal(profile.Calories, 1816m, "weight loss");
profile.Goal = 2;
Equal(profile.Calories, 2456m, "weight gain");
profile.CustomCalories = 2000;
Equal(profile.Calories, 2000, "manual calories override");
Equal(profile.Protein, 125, "protein grams");
Equal(profile.Fat, 66.7m, "fat grams");
Equal(profile.Carbs, 225, "carbohydrate grams");
profile.CustomProtein = 150;
Equal(profile.Protein, 150, "manual protein override");
Equal(NutritionCalculator.Kilojoules(100), 418.4m, "kcal to kJ");
Equal(NutritionCalculator.Kilojoules(0), 0, "zero energy");
profile.Activity = 7;
Reject(() => NutritionCalculator.Calories(profile), "invalid activity");
var valid = new BackupService.BackupData(1, DateTime.UtcNow,
    [new UserProfile { Id = 1 }], [], [], []);
BackupService.Validate(valid); passed++;
Reject(() => BackupService.Validate(valid with { Version = 99 }), "unknown backup version");
Reject(() => BackupService.Validate(valid with { Profiles = [] }), "missing profiles");
Reject(() => BackupService.Validate(valid with {
    Entries = [new DiaryEntry { Id = 1, UserProfileId = 999, Product = "Test", Mass = 100 }]
}), "orphan diary entry");
Reject(() => BackupService.Validate(valid with {
    Products = [new DnevnikPitaniya.ProductInfo("Test", -1, 0, 0, 0) { Id = 1 }]
}), "negative calories");
Reject(() => BackupService.Validate(valid with {
    Profiles = [new UserProfile { Id = 1 }, new UserProfile { Id = 1 }]
}), "duplicate identifiers");
using (var db = new DiaryDbContext(new DbContextOptionsBuilder<DiaryDbContext>()
    .UseSqlServer(@"Server=(localdb)\MSSQLLocalDB;Database=UnusedMigrationCheck;Trusted_Connection=True").Options))
{
    if (db.Database.HasPendingModelChanges())
        throw new Exception("Model differs from migration snapshot");
    Console.WriteLine("PASS migration snapshot matches model"); passed++;
    string sql = db.GetService<IMigrator>().GenerateScript();
    foreach (string table in new[] { "Profiles", "Products", "Entries", "Measurements" })
    {
        if (!sql.Contains("CREATE TABLE dbo." + table))
            throw new Exception("Migration missing table: " + table);
        passed++;
    }
    if (!sql.Contains("__EFMigrationsHistory") || !sql.Contains("COL_LENGTH") ||
        sql.Contains("DROP TABLE") || sql.Contains("DELETE FROM"))
        throw new Exception("Unsafe or incomplete initial migration script");
    Console.WriteLine("PASS non-destructive migration script for new and legacy databases"); passed++;
}
passed += await AuthenticationChecks.RunAsync();
passed += await BackupChecks.RunAsync();
passed += await SearchConnectionChecks.RunAsync();
passed += DiaryViewModelChecks.Run();
Console.WriteLine($"All {passed} checks passed. No database changes.");



if (args.Contains("--sql"))
{
    try { await SqlMigrationChecks.RunAsync(); }
    catch (Exception ex) { Console.Error.WriteLine("FAIL SQL integration: " + ex.GetBaseException().Message); Environment.ExitCode = 1; }
}
if (args.Contains("--online"))
{
    try { await OnlineApiChecks.RunAsync(); }
    catch (Exception ex) { Console.Error.WriteLine("FAIL live online search: " + ex.Message); Environment.ExitCode = 1; }
}
