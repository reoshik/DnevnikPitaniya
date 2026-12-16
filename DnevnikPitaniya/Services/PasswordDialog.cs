using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace DnevnikPitaniya;

// Пароли читаются из PasswordBox только при подтверждении и не попадают в привязки или журнал.
public sealed class PasswordDialog : Window
{
    private readonly PasswordBox current = new() { MaxLength = 128, MinHeight = 40 };
    private readonly PasswordBox next = new() { MaxLength = 128, MinHeight = 40 };
    private readonly PasswordBox repeat = new() { MaxLength = 128, MinHeight = 40 };
    private readonly TextBlock error = new() { Foreground = Brushes.Firebrick, TextWrapping = TextWrapping.Wrap };
    public string? SavedHash { get; private set; }
    public PasswordDialog(Window owner, UserProfile profile, bool change)
    {
        Owner = owner; Title = change ? "Пароль профиля" : "Вход в профиль";
        Width = 460; SizeToContent = SizeToContent.Height; ResizeMode = ResizeMode.NoResize;
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
        Background = (Brush)new BrushConverter().ConvertFromString("#F7F4FA")!;
        FontFamily = new FontFamily("Segoe UI"); FontSize = 14;
        var panel = new StackPanel { Margin = new Thickness(26) };
        panel.Children.Add(new TextBlock { Text = profile.Name, FontSize = 23,
            FontWeight = FontWeights.SemiBold, TextWrapping = TextWrapping.Wrap });
        bool protectedProfile = profile.PasswordHash != null;
        void Field(string label, Control box)
        {
            panel.Children.Add(new TextBlock { Text = label, Margin = new Thickness(0, 16, 0, 6) });
            panel.Children.Add(box);
        }
        if (protectedProfile || !change) Field(change ? "Текущий пароль" : "Пароль", current);
        if (change)
        {
            Field("Новый пароль (8–128 символов)", next);
            Field("Повторите новый пароль", repeat);
            panel.Children.Add(new TextBlock { Text = "Пустой новый пароль отключает вход по паролю. " +
                "Пароль ограничивает вход в приложении; база и резервные копии не зашифрованы.",
                FontSize = 12, Foreground = Brushes.DimGray, TextWrapping = TextWrapping.Wrap,
                Margin = new Thickness(0, 12, 0, 12) });
        }
        panel.Children.Add(error);
        var save = new Button { Content = change ? "Сохранить" : "Войти", IsDefault = true,
            Style = (Style)FindResource("MainWindow_ButtonBase"), Margin = new Thickness(0, 16, 0, 8) };
        bool closed = false;
        save.Click += async (_, _) =>
        {
            save.IsEnabled = false;
            try
            {
                string entered = current.Password;
                bool authorized = !protectedProfile || await Task.Run(() => PasswordHasher.Verify(entered, profile.PasswordHash));
                if (closed) return;
                if (!authorized)
                {
                    error.Text = "Неверный пароль. Попробуйте ещё раз.";
                    current.Clear();
                    await Task.Delay(1000);
                    if (closed) return;
                    current.Focus(); return;
                }
                if (change)
                {
                    if (next.Password != repeat.Password) { error.Text = "Пароли не совпадают."; return; }
                    string password = next.Password;
                    SavedHash = password.Length == 0 ? null : await Task.Run(() => PasswordHasher.Hash(password));
                    if (closed) return;
                }
                DialogResult = true;
            }
            catch (ArgumentException ex) { error.Text = ex.Message; }
            finally { if (!closed) save.IsEnabled = true; }
        };
        panel.Children.Add(save);
        panel.Children.Add(new Button { Content = "Отмена", IsCancel = true, Padding = new Thickness(12) });
        Content = new ScrollViewer { Content = panel, VerticalScrollBarVisibility = ScrollBarVisibility.Auto };
        MaxHeight = SystemParameters.WorkArea.Height;
        Loaded += (_, _) => { if (protectedProfile || !change) current.Focus(); else next.Focus(); };
        Closed += (_, _) => { closed = true; current.Clear(); next.Clear(); repeat.Clear(); };
    }
    public static bool Authorize(Window owner, UserProfile profile) =>
        profile.PasswordHash == null || new PasswordDialog(owner, profile, false).ShowDialog() == true;
}
