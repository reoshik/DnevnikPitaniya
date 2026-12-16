using System.Windows;
namespace DnevnikPitaniya;

public partial class ProfileWindow : Window
{
    private readonly ProfileViewModel viewModel;
    public UserProfile? SavedProfile => viewModel.SavedProfile;
    public ProfileWindow(UserProfile profile)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        viewModel = new ProfileViewModel(profile, new ProfileDialogs(this));
        DataContext = viewModel;
        viewModel.CloseRequested += result => DialogResult = result;
    }
    private sealed class ProfileDialogs(Window owner) : IProfileDialogs
    {
        public bool ConfirmLowWeight(string reason) => MessageBox.Show(owner,
            reason + Environment.NewLine + Environment.NewLine +
            "При недостаточном весе дальнейшее похудение может привести " +
            "к слабости, потере мышечной массы и нехватке питательных веществ. " +
            "Перед снижением веса лучше обсудить цель с врачом.",
            "Вы уверены, что хотите продолжить?", MessageBoxButton.YesNo,
            MessageBoxImage.Warning, MessageBoxResult.No) == MessageBoxResult.Yes;
    }
}
