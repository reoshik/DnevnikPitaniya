using System.Windows;
namespace DnevnikPitaniya;

public partial class SettingsWindow : Window
{
    public SettingsWindow(ISettingsStore? store = null)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        var viewModel = new SettingsViewModel(store ?? new SettingsStore());
        DataContext = viewModel;
        viewModel.CloseRequested += result => DialogResult = result;
    }
}
