namespace DnevnikPitaniya;

public sealed class ProfilesViewModel : AsyncViewModel
{
    private readonly int activeId;
    private readonly IProfilesRepository repository;
    private readonly IProfilesDialogs dialogs;
    private List<UserProfile> profiles = [];
    private UserProfile? selected;
    public IReadOnlyList<UserProfile> Profiles => profiles;
    public UserProfile? SelectedItem
    {
        get => selected;
        set { if (Set(ref selected, value)) RefreshCommands(); }
    }
    public UserProfile? SelectedProfile { get; private set; }
    public event Action<bool>? CloseRequested;
    public AsyncCommand LoadCommand { get; }
    public AsyncCommand CreateCommand { get; }
    public AsyncCommand DeleteCommand { get; }
    public AsyncCommand SelectCommand { get; }
    public ProfilesViewModel(int activeId, IProfilesRepository repository, IProfilesDialogs dialogs)
    {
        this.activeId = activeId; this.repository = repository; this.dialogs = dialogs;
        LoadCommand = Command(() => RunAsync(async () =>
        {
            var data = await repository.LoadAsync();
            profiles = data.OrderBy(x => x.Id).ToList();
            Notify(nameof(Profiles));
            SelectedItem = profiles.FirstOrDefault(x => x.Id == activeId) ?? profiles.FirstOrDefault();
            Status = "";
        }));
        CreateCommand = Command(CreateAsync);
        DeleteCommand = Command(DeleteAsync, () => SelectedItem != null);
        SelectCommand = Command(() =>
        {
            if (SelectedItem != null)
            {
                SelectedProfile = SelectedItem;
                CloseRequested?.Invoke(true);
            }
            return Task.CompletedTask;
        }, () => SelectedItem != null);
    }
    protected override void RefreshCommands()
    {
        LoadCommand?.Refresh(); CreateCommand?.Refresh(); DeleteCommand?.Refresh(); SelectCommand?.Refresh();
    }
    private async Task CreateAsync()
    {
        if (dialogs.CreateProfile() is not { } profile) return;
        await RunAsync(async () =>
        {
            await repository.CreateAsync(profile);
            profiles = profiles.Append(profile).OrderBy(x => x.Id).ToList();
            Notify(nameof(Profiles));
            SelectedItem = profile;
            Status = "Профиль создан. Нажмите «Выбрать», чтобы переключиться.";
        });
    }
    private async Task DeleteAsync()
    {
        if (SelectedItem is not { } profile) return;
        if (profile.Id == activeId)
        {
            Status = "Сначала переключитесь на другой профиль. Активный профиль удалить нельзя.";
            return;
        }
        if (!dialogs.ConfirmDelete(profile)) return;
        await RunAsync(async () =>
        {
            await repository.DeleteAsync(profile);
            profiles = profiles.Where(x => x.Id != profile.Id).ToList();
            Notify(nameof(Profiles));
            SelectedItem = profiles.FirstOrDefault(x => x.Id == activeId) ?? profiles.FirstOrDefault();
            Status = "Профиль удалён.";
        });
    }
}
