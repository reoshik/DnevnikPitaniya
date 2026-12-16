namespace DnevnikPitaniya;

public interface IProfilesRepository
{
    Task<List<UserProfile>> LoadAsync();
    Task CreateAsync(UserProfile profile);
    Task DeleteAsync(UserProfile profile);
}
public interface IProfilesDialogs
{
    UserProfile? CreateProfile();
    bool ConfirmDelete(UserProfile profile);
}
public interface ISettingsStore
{
    bool UseKilojoules { get; }
    void SaveEnergyUnit(bool useKilojoules);
}
