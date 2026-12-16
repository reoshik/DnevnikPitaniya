using System.Windows;

namespace DnevnikPitaniya;

public partial class EntryEditorWindow : Window
{
    private readonly EntryEditorViewModel viewModel;
    public DiaryEntry? SavedEntry => viewModel.SavedEntry;
    public EntryEditorWindow(DiaryEntry entry, IEnumerable<ProductInfo> products)
    {
        InitializeComponent(); WindowSizing.FitToWorkArea(this);
        viewModel = new EntryEditorViewModel(entry, products); DataContext = viewModel;
        viewModel.Accepted += () => DialogResult = true;
    }
}
