using System.Globalization;
using System.Windows;
using System.Windows.Controls;
namespace DnevnikPitaniya;

public sealed class DiaryDialogs(Window owner) : IDiaryDialogs
{
    public DiaryEntry? EditEntry(DiaryEntry entry, IReadOnlyList<ProductInfo> products)
    {
        var editor = new EntryEditorWindow(entry, products) { Owner = owner };
        return editor.ShowDialog() == true ? editor.SavedEntry : null;
    }
    public bool ConfirmDelete(DiaryEntry entry) => MessageBox.Show(owner,
        $"Удалить «{entry.Product}» из дневника?", "Удаление записи",
        MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;

    public decimal? EditMass(DiaryEntry entry)
    {
            var input = new TextBox { Text = entry.Mass.ToString(), Margin = new Thickness(0, 12, 0, 12) };
            var error = new TextBlock { TextWrapping = TextWrapping.Wrap, Foreground = System.Windows.Media.Brushes.Firebrick };
            var save = new Button { Content = "Сохранить", Padding = new Thickness(14, 8, 14, 8), IsDefault = true };
            var cancel = new Button { Content = "Отмена", Padding = new Thickness(14, 8, 14, 8), Margin = new Thickness(0, 8, 0, 0), IsCancel = true };
            var panel = new StackPanel { Margin = new Thickness(24) };
            panel.Children.Add(new TextBlock { Text = entry.Product + " — масса, г", TextWrapping = TextWrapping.Wrap });
            panel.Children.Add(input);
            panel.Children.Add(error);
            panel.Children.Add(save);
            panel.Children.Add(cancel);
            var dialog = new Window { Title = "Изменить массу", Owner = owner,
                Content = panel, Width = 360, SizeToContent = SizeToContent.Height,
                ResizeMode = ResizeMode.NoResize, WindowStartupLocation = WindowStartupLocation.CenterOwner };
            decimal mass = entry.Mass;
            save.Click += (_, _) =>
            {
                if (!PortionCalculator.TryMass(input.Text, out mass))
                {
                    error.Text = PortionCalculator.MassError;
                    return;
                }
                dialog.DialogResult = true;
            };
            return dialog.ShowDialog() == true ? mass : null;
    }
}
