using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
namespace DnevnikPitaniya;

public partial class WeightWindow : Window
{
    private readonly WeightViewModel viewModel;
    public WeightWindow(int profileId, IWeightRepository? repository = null)
    {
        InitializeComponent();
        WindowSizing.FitToWorkArea(this);
        viewModel = new WeightViewModel(profileId, repository ?? new WeightStore(), new WeightDialogs(this));
        DataContext = viewModel;
        viewModel.PropertyChanged += (_, e) => { if (e.PropertyName == nameof(WeightViewModel.Items)) DrawChart(); };
        Loaded += LoadData;
    }
    private async void LoadData(object sender, RoutedEventArgs e)
    {
        Loaded -= LoadData;
        await viewModel.LoadCommand.ExecuteAsync();
    }
    private sealed class WeightDialogs(Window owner) : IWeightDialogs
    {
        public bool ConfirmDelete(WeightMeasurement item) => MessageBox.Show(owner,
            "Удалить выбранное измерение?", "История веса", MessageBoxButton.YesNo,
            MessageBoxImage.Question, MessageBoxResult.No) == MessageBoxResult.Yes;
    }
    private void Chart_SizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();
    private void DrawChart()
    {
        if (Chart == null || viewModel == null) return;
        var items = viewModel.Items;
        Chart.Children.Clear();
        if (items.Count == 0) return;
        double width = Math.Max(Chart.ActualWidth - 90, 1);
        decimal min = items.Min(x => x.Weight) - 1, max = items.Max(x => x.Weight) + 1;
        double days = Math.Max((items[^1].Date - items[0].Date).TotalDays, 1);
        var line = new Polyline { Stroke = Brushes.MediumPurple, StrokeThickness = 2 };
        foreach (var item in items)
        {
            double x = 40 + (item.Date - items[0].Date).TotalDays / days * width;
            double y = 175 - (double)((item.Weight - min) / (max - min)) * 150;
            line.Points.Add(new Point(x, y));
            var dot = new Ellipse { Width = 8, Height = 8, Fill = Brushes.MediumPurple,
                ToolTip = $"{item.Date:dd.MM.yyyy}: {item.Weight:0.##} кг" };
            Canvas.SetLeft(dot, x - 4); Canvas.SetTop(dot, y - 4); Chart.Children.Add(dot);
        }
        Chart.Children.Insert(0, line);
        foreach (decimal value in new[] { min, max })
        {
            var label = new TextBlock { Text = $"{value:0.#}" };
            Canvas.SetTop(label, value == min ? 165 : 15);
            Chart.Children.Add(label);
        }
    }
}
