using Microsoft.EntityFrameworkCore;
using System.Windows;
namespace DnevnikPitaniya;

public partial class ProfilesWindow : Window
{
    private readonly int activeId;
    public UserProfile? SelectedProfile { get; private set; }
    public ProfilesWindow(int activeId)
    {
        InitializeComponent();
        this.activeId = activeId;
        Loaded += async (_, _) => await RunAsync(RefreshAsync);
    }
    private async Task RefreshAsync()
    {
        using var db = new DiaryDbContext();
        var profiles = await db.Profiles.AsNoTracking().OrderBy(x => x.Id).ToListAsync();
        ProfilesList.ItemsSource = profiles;
        ProfilesList.SelectedItem = profiles.FirstOrDefault(x => x.Id == activeId) ?? profiles.FirstOrDefault();
    }
    private async Task RunAsync(Func<Task> action)
    {
        IsEnabled = false;
        try { await action(); StatusText.Text = ""; }
        catch (Exception ex) { StatusText.Text = "Не удалось выполнить действие: " + ex.Message; }
        finally { IsEnabled = true; }
    }
    private void Select_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesList.SelectedItem is not UserProfile profile) return;
        SelectedProfile = profile;
        DialogResult = true;
    }
    private async void Create_Click(object sender, RoutedEventArgs e)
    {
        var editor = new ProfileWindow(new UserProfile()) { Owner = this };
        if (editor.ShowDialog() != true || editor.SavedProfile is not { } profile) return;
        await RunAsync(async () =>
        {
            using var db = new DiaryDbContext();
            db.Profiles.Add(profile);
            await db.SaveChangesAsync();
            await RefreshAsync();
            ProfilesList.SelectedItem = ((IEnumerable<UserProfile>)ProfilesList.ItemsSource)
                .First(x => x.Id == profile.Id);
        });
    }
    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (ProfilesList.SelectedItem is not UserProfile profile) return;
        if (profile.Id == activeId)
        {
            StatusText.Text = "Сначала переключитесь на другой профиль. Активный профиль удалить нельзя.";
            return;
        }
        if (MessageBox.Show(this,
            $"Удалить профиль «{profile.Name}», его дневник и историю веса? Это действие нельзя отменить.",
            "Удаление профиля", MessageBoxButton.YesNo, MessageBoxImage.Warning,
            MessageBoxResult.No) != MessageBoxResult.Yes) return;
        await RunAsync(async () =>
        {
            using var db = new DiaryDbContext();
            db.Profiles.Remove(profile);
            await db.SaveChangesAsync();
            await RefreshAsync();
        });
    }
}
