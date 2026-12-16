using System.Windows;

namespace DnevnikPitaniya;

public partial class LoginWindow : Window
{
    private readonly LocalAuthentication authentication;
    private bool closed;
    private int registeredProfileId;
    public LoginWindow() : this(new ProfilesStore()) { }
    public LoginWindow(IProfilesRepository repository)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        authentication = new LocalAuthentication(repository);
        Form.IsEnabled = false;
        Loaded += LoadData;
        Closed += (_, _) => { closed = true; PasswordInput.Clear(); };
    }
    private async void LoadData(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadData;
        await ConnectAsync();
    }
    private async void Retry_Click(object sender, RoutedEventArgs e) => await ConnectAsync();
    private async Task ConnectAsync()
    {
        RetryButton.Visibility = Visibility.Collapsed;
        Form.IsEnabled = false;
        LoadingText.Text = "Подключаем локальную базу…";
        try
        {
            await LocalAuthentication.PrepareDatabaseAsync();
            var profiles = await authentication.LoadProfilesAsync();
            if (closed) return;
            SignInButton.IsEnabled = profiles.Count > 0;
            LoadingText.Text = profiles.Count == 0 ? "Создай аккаунт, чтобы начать вести дневник." : "";
            ErrorText.Text = "";
            Form.IsEnabled = true;
            NameInput.Focus();
        }
        catch (Exception ex)
        {
            if (closed) return;
            LoadingText.Text = StartupErrors.Describe(ex);
            RetryButton.Visibility = Visibility.Visible;
        }
    }
    private async void SignIn_Click(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(NameInput.Text))
        {
            ErrorText.Text = "Введите имя пользователя.";
            NameInput.Focus();
            return;
        }
        Form.IsEnabled = false;
        try
        {
            string password = PasswordInput.Password;
            var profile = await authentication.SignInAsync(NameInput.Text, password);
            if (closed) return;
            if (profile == null)
            {
                PasswordInput.Clear();
                ErrorText.Text = "Неверное имя пользователя или пароль.";
                await Task.Delay(1000);
                return;
            }
            OpenDiary(profile, profile.Id == registeredProfileId);
        }
        catch (Exception ex) { if (!closed) ErrorText.Text = "Не удалось войти: " + ex.Message; }
        finally
        {
            if (!closed) { Form.IsEnabled = true; PasswordInput.Focus(); }
        }
    }
    private void Register_Click(object sender, RoutedEventArgs e)
    {
        var registration = new RegistrationWindow(authentication) { Owner = this };
        if (registration.ShowDialog() == true && registration.RegisteredProfile is { } profile)
        {
            registeredProfileId = profile.Id;
            NameInput.Text = profile.Name;
            PasswordInput.Clear();
            SignInButton.IsEnabled = true;
            LoadingText.Text = "Аккаунт создан. Введите пароль и нажмите «Войти».";
            ErrorText.Text = "";
            PasswordInput.Focus();
        }
    }
    private void OpenDiary(UserProfile profile, bool setup)
    {
        var main = new MainWindow(profile, setup);
        Application.Current.MainWindow = main;
        main.Show();
        Close();
    }
    private void ForgotPassword_Click(object sender, RoutedEventArgs e) => MessageBox.Show(this,
        "Автоматического восстановления пароля пока нет. Проверь раскладку клавиатуры и Caps Lock. " +
        "Можно выбрать другой профиль или создать новый; прежние данные останутся в старом профиле.",
        "Восстановление доступа", MessageBoxButton.OK, MessageBoxImage.Information);
}
