using System.Windows;
namespace DnevnikPitaniya;

public partial class ProfilesWindow : Window
{
    private readonly ProfilesViewModel viewModel;
    public UserProfile? SelectedProfile => viewModel.SelectedProfile;
    public ProfilesWindow(int activeId, IProfilesRepository? repository = null)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        viewModel = new ProfilesViewModel(activeId, repository ?? new ProfilesStore(), new ProfileDialogs(this));
        DataContext = viewModel;
        viewModel.CloseRequested += result => DialogResult = result;
        Loaded += LoadData;
    }
    private async void LoadData(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadData;
        await viewModel.LoadCommand.ExecuteAsync();
    }
    private sealed class ProfileDialogs(Window owner) : IProfilesDialogs
    {
        public UserProfile? CreateProfile()
        {
            var editor = new ProfileWindow(new UserProfile()) { Owner = owner };
            if (editor.ShowDialog() != true || editor.SavedProfile is not { } created) return null;
            var password = new PasswordDialog(owner, created, true) { Title = "Пароль нового профиля (необязательно)" };
            if (password.ShowDialog() != true) return null;
            created.PasswordHash = password.SavedHash;
            return created;
        }
        public bool ConfirmDelete(UserProfile profile) => PasswordDialog.Authorize(owner, profile) && MessageBox.Show(owner,
            $"Удалить профиль «{profile.Name}», его дневник и историю веса? Это действие нельзя отменить.",
            "Удаление профиля", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) == MessageBoxResult.Yes;
    }
}
