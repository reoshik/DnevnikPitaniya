using System.IO;
using Xunit;

namespace DnevnikPitaniya.Tests;

public sealed class AuthenticationTests
{
    private const string Password = "DiaryTest_123";

    [Fact(DisplayName = "Регистрация сохраняет имя и хеш вместо открытого пароля")]
    public async Task RegistrationHashesPassword()
    {
        var repository = new MemoryProfiles();
        var created = await new LocalAuthentication(repository).RegisterAsync("  Яна  ", Password, Password);
        Assert.Same(created, Assert.Single(repository.Profiles));
        Assert.Equal("Яна", created.Name);
        Assert.NotEqual(Password, created.PasswordHash);
        Assert.True(PasswordHasher.IsValidFormat(created.PasswordHash));
        Assert.True(PasswordHasher.Verify(Password, created.PasswordHash));
    }

    [Fact(DisplayName = "Верные имя и пароль разрешают вход")]
    public async Task CorrectCredentialsAccepted()
    {
        var repository = new MemoryProfiles(); var auth = new LocalAuthentication(repository);
        var created = await auth.RegisterAsync("Яна", Password, Password);
        Assert.Same(created, await auth.SignInAsync("  яНА ", Password));
    }

    [Fact(DisplayName = "Неверный пароль запрещает вход")]
    public async Task WrongPasswordRejected()
    {
        var repository = new MemoryProfiles(); var auth = new LocalAuthentication(repository);
        await auth.RegisterAsync("Яна", Password, Password);
        Assert.Null(await auth.SignInAsync("Яна", "incorrect"));
    }

    [Fact(DisplayName = "Вход в несуществующий аккаунт отклоняется")]
    public async Task UnknownNameRejected() => Assert.Null(await
        new LocalAuthentication(new MemoryProfiles()).SignInAsync("Неизвестный", Password));

    [Fact(DisplayName = "Повторная регистрация имени отклоняется без новой записи")]
    public async Task DuplicateNameRejected()
    {
        var repository = new MemoryProfiles(); var auth = new LocalAuthentication(repository);
        await auth.RegisterAsync("Яна", Password, Password);
        await Assert.ThrowsAsync<ArgumentException>(() => auth.RegisterAsync(" яна ", Password, Password));
        Assert.Single(repository.Profiles);
    }

    [Fact(DisplayName = "Короткий пароль не позволяет создать аккаунт")]
    public async Task ShortPasswordRejected()
    {
        var repository = new MemoryProfiles();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new LocalAuthentication(repository).RegisterAsync("Яна", "123", "123"));
        Assert.Empty(repository.Profiles);
    }

    [Fact(DisplayName = "Несовпадающие пароли не позволяют создать аккаунт")]
    public async Task ConfirmationMismatchRejected()
    {
        var repository = new MemoryProfiles();
        await Assert.ThrowsAsync<ArgumentException>(() =>
            new LocalAuthentication(repository).RegisterAsync("Яна", Password, Password + "x"));
        Assert.Empty(repository.Profiles);
    }

    [Fact(DisplayName = "Ошибка сохранения регистрации не выдаёт успешный результат")]
    public async Task SaveFailurePropagates()
    {
        var repository = new MemoryProfiles { FailSave = true };
        await Assert.ThrowsAsync<IOException>(() =>
            new LocalAuthentication(repository).RegisterAsync("Яна", Password, Password));
        Assert.Empty(repository.Profiles);
    }

    // Изолированное хранилище: тесты проверяют сервис, не затрагивая пользовательскую базу.
    private sealed class MemoryProfiles : IProfilesRepository
    {
        public List<UserProfile> Profiles { get; } = [];
        public bool FailSave { get; init; }
        public Task<List<UserProfile>> LoadAsync() => Task.FromResult(Profiles.ToList());
        public Task CreateAsync(UserProfile profile)
        {
            if (FailSave) throw new IOException("Ошибка тестового хранилища");
            profile.Id = Profiles.Count + 1; Profiles.Add(profile); return Task.CompletedTask;
        }
        public Task DeleteAsync(UserProfile profile) { Profiles.Remove(profile); return Task.CompletedTask; }
    }
}
