using System.ComponentModel;
using System.Windows;
namespace DnevnikPitaniya;

public partial class RegistrationWindow : Window
{
    private readonly LocalAuthentication authentication;
    private bool saving;
    public UserProfile? RegisteredProfile { get; private set; }
    public RegistrationWindow(LocalAuthentication authentication)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        this.authentication = authentication;
        Loaded += (_, _) => NameInput.Focus();
        // Не оставляем созданный аккаунт незаметно после закрытия окна во время сохранения.
        Closing += (_, e) => { if (saving) e.Cancel = true; };
        Closed += (_, _) => { PasswordInput.Clear(); ConfirmationInput.Clear(); };
    }
    private async void Register_Click(object sender, RoutedEventArgs e)
    {
        saving = true;
        Form.IsEnabled = false;
        try
        {
            RegisteredProfile = await authentication.RegisterAsync(NameInput.Text,
                PasswordInput.Password, ConfirmationInput.Password);
            saving = false;
            DialogResult = true;
        }
        catch (Exception ex) { ErrorText.Text = ex.Message; }
        finally { saving = false; Form.IsEnabled = true; }
    }
}
