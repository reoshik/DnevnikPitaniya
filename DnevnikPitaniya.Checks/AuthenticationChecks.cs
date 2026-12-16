using DnevnikPitaniya;
using System.IO;

internal static class AuthenticationChecks
{
    public static async Task<int> RunAsync()
    {
        int count = 0;
        void Check(bool ok, string name)
        {
            if (!ok) throw new Exception(name);
            Console.WriteLine("PASS " + name); count++;
        }
        var repository = new MemoryProfiles();
        var auth = new LocalAuthentication(repository);
        var created = await auth.RegisterAsync("  Яна  ", "password123", "password123");
        Check(created.Id > 0 && created.Name == "Яна" && created.PasswordHash != "password123" &&
            PasswordHasher.Verify("password123", created.PasswordHash), "registration persists trimmed profile with password hash");
        Check(await auth.SignInAsync(created.Id, "password123") == created, "registered profile signs in");
        Check(await auth.SignInAsync(created.Id, "incorrect") == null, "wrong password denied");
        Check(await auth.SignInAsync("  яНа  ", "password123") == created, "typed login ignores case and surrounding spaces");
        Check(await auth.SignInAsync("Яна", "incorrect") == null, "typed login rejects wrong password");
        Check(await auth.SignInAsync("Неизвестный", "password123") == null, "typed login rejects unknown name");
        Check(await auth.SignInAsync(999, "password123") == null, "missing profile denied");
        async Task Reject(string name, string password, string confirmation, string message)
        {
            int before = repository.Profiles.Count;
            try { await auth.RegisterAsync(name, password, confirmation); }
            catch (ArgumentException) { Check(repository.Profiles.Count == before, message); return; }
            throw new Exception(message);
        }
        await Reject("яна", "password123", "password123", "duplicate profile name rejected ignoring case");
        await Reject(" ", "password123", "password123", "empty registration name rejected");
        await Reject("Другая", "short", "short", "short registration password rejected");
        await Reject("Другая", "password123", "password124", "password confirmation mismatch rejected");
        created.PasswordHash = PasswordHasher.Hash("changed123");
        Check(await auth.SignInAsync(created.Id, "password123") == null &&
            await auth.SignInAsync(created.Id, "changed123") == created, "login uses current stored password");
        var legacy = new UserProfile { Id = 90, Name = "Старый профиль" };
        repository.Profiles.Add(legacy);
        Check(await auth.SignInAsync(legacy.Id, "") == legacy, "existing profile without password remains accessible");
        repository.Fail = true;
        try { await auth.RegisterAsync("Новый", "password123", "password123"); }
        catch (IOException) { Check(repository.Profiles.Count == 2, "failed registration leaves profiles unchanged"); }
        return count;
    }
    private sealed class MemoryProfiles : IProfilesRepository
    {
        public List<UserProfile> Profiles { get; } = [];
        public bool Fail { get; set; }
        public Task<List<UserProfile>> LoadAsync() => Task.FromResult(Profiles.ToList());
        public Task CreateAsync(UserProfile profile)
        {
            if (Fail) throw new IOException("Simulated save failure");
            profile.Id = Profiles.Count + 1; Profiles.Add(profile); return Task.CompletedTask;
        }
        public Task DeleteAsync(UserProfile profile) { Profiles.Remove(profile); return Task.CompletedTask; }
    }
}
