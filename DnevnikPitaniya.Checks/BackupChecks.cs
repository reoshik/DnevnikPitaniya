using DnevnikPitaniya;
using System.IO;
using System.Text.Json;

internal static class BackupChecks
{
    public static async Task<int> RunAsync()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            Console.WriteLine("PASS " + name); count++;
        }
        var day = new DateTime(2024, 1, 2);
        BackupService.BackupData Valid() => new(1, DateTime.UtcNow,
            [new UserProfile { Id = 7 }],
            [new ProductInfo("Йогурт", 97, 9, 5, 3.6m) { Id = 9 }],
            [new DiaryEntry { Id = 11, UserProfileId = 7, Date = day, Meal = "Завтрак",
                Product = "Йогурт", Mass = 150, Calories = 145.5m }],
            [new WeightMeasurement { Id = 12, UserProfileId = 7, Date = day, Weight = 70 }]);
        void Reject(Action<BackupService.BackupData> change, string name)
        {
            var data = Valid(); change(data);
            try { BackupService.Validate(data); }
            catch (InvalidDataException) { Check(true, name); return; }
            throw new Exception(name + ": invalid backup accepted");
        }
        BackupService.Validate(Valid()); Check(true, "complete backup accepted");
        Reject(x => x.Products[0].Brand = null!, "backup null brand rejected before filtering");
        Reject(x => x.Products[0].Category = null!, "backup null category rejected");
        Reject(x => x.Products[0].Calories = decimal.MaxValue, "backup SQL decimal overflow rejected");
        Reject(x => x.Profiles[0].TargetWeight = 0, "backup invalid target weight rejected");
        Reject(x => x.Profiles[0].CustomCalories = decimal.MaxValue, "backup unsafe manual norm rejected");
        Reject(x => x.Entries[0].Meal = "Несуществующий", "backup unknown meal rejected");
        Reject(x => x.Entries[0].Mass = 0.00001m, "backup portion below storage precision rejected");
        Reject(x => x.Measurements[0].UserProfileId = 999, "backup orphan measurement rejected");
        Reject(x => x.Measurements.Add(new WeightMeasurement { Id = 13, UserProfileId = 7,
            Date = day.AddHours(12), Weight = 71 }), "backup same-day measurements with different times rejected");
        var multiple = Valid();
        multiple.Profiles.Add(new UserProfile { Id = 8 });
        multiple.Measurements.Add(new WeightMeasurement { Id = 13, UserProfileId = 8, Date = day, Weight = 75 });
        BackupService.Validate(multiple); Check(true, "backup allows measurements of different profiles on same day");

        var service = new BackupService();
        var invalid = Valid(); invalid.Products[0].Brand = null!;
        try { await service.RestoreAsync(invalid); throw new Exception("restore accepted invalid input"); }
        catch (InvalidDataException) { Check(true, "invalid restore rejected without opening SQL database"); }
        string directory = Path.Combine(Path.GetTempPath(), "DnevnikBackupChecks_" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(directory);
        string path = Path.Combine(directory, "backup.json");
        try
        {
            await File.WriteAllTextAsync(path, JsonSerializer.Serialize(Valid()));
            var loaded = await service.ReadAsync(path);
            Check(loaded.Profiles[0].Id == 7 && loaded.Products[0].Name == "Йогурт" &&
                loaded.Entries[0].Calories == 145.5m && loaded.Measurements[0].Weight == 70,
                "backup JSON round trip retains Cyrillic decimals and identifiers");
            string originalJson = await File.ReadAllTextAsync(path);
            File.SetAttributes(path, FileAttributes.ReadOnly);
            bool failedWrite = false;
            try { await AtomicFile.WriteTextAsync(path, "replacement"); }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException) { failedWrite = true; }
            finally { File.SetAttributes(path, FileAttributes.Normal); }
            Check(failedWrite && await File.ReadAllTextAsync(path) == originalJson && Directory.GetFiles(directory).Length == 1,
                "failed atomic export preserves existing file and cleans temporary file");
            await File.WriteAllTextAsync(path, """
                {"Version":1,"CreatedUtc":"2024-01-02T00:00:00Z",
                 "Profiles":[{"Id":7,"Name":"Старый профиль","Goal":0}],
                 "Products":[{"Id":9,"Name":"Йогурт","Calories":97,"Protein":9,"Fat":5,"Carbs":3.6}],
                 "Entries":[],"Measurements":[]}
                """);
            loaded = await service.ReadAsync(path);
            Check(loaded.Profiles[0].TargetWeight == null && loaded.Profiles[0].CustomCalories == null &&
                loaded.Products[0].Brand == "" && loaded.Products[0].Category == "Другое",
                "legacy backup without optional fields remains compatible");
            foreach (string broken in new[] { "", "null", "{bad JSON", "{\"Version\":99}" })
            {
                await File.WriteAllTextAsync(path, broken);
                try { await service.ReadAsync(path); throw new Exception("damaged backup accepted"); }
                catch (InvalidDataException ex) { Check(!string.IsNullOrWhiteSpace(ex.Message), "damaged backup has readable error"); }
            }
            using (var file = File.Create(path)) file.SetLength(50L * 1024 * 1024 + 1);
            try { await service.ReadAsync(path); throw new Exception("oversized backup accepted"); }
            catch (InvalidDataException ex) { Check(ex.Message.Contains("50 МБ"), "oversized backup rejected before parsing"); }
        }
        finally { File.Delete(path); Directory.Delete(directory); }
        return count;
    }
}
