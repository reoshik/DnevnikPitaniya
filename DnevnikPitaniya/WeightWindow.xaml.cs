using System.Globalization;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace DnevnikPitaniya;
public partial class WeightWindow : Window
{
    private readonly int profileId;
    private readonly WeightStore store = new();
    private List<WeightMeasurement> items = [];
    public WeightWindow(int profileId)
    {
        InitializeComponent();
        this.profileId = profileId;
        DateBox.SelectedDate = DateTime.Today;
        DateBox.DisplayDateEnd = DateTime.Today;
        Loaded += async (_, _) => await RunAsync(RefreshAsync);
    }
    private async Task RefreshAsync()
    {
        items = await store.LoadAsync(profileId);
        HistoryGrid.ItemsSource = items.OrderByDescending(x => x.Date).ToList();
        DrawChart();
    }
    private async Task RunAsync(Func<Task> action)
    {
        IsEnabled = false;
        try { await action(); StatusText.Text = ""; }
        catch (Exception ex) { StatusText.Text = "Не удалось выполнить действие: " + ex.Message; }
        finally { IsEnabled = true; }
    }
    private async void Save_Click(object sender, RoutedEventArgs e)
    {
        if (DateBox.SelectedDate is not DateTime date || date.Date > DateTime.Today ||
            !decimal.TryParse(WeightBox.Text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal weight) || weight < 30 || weight > 400)
        {
            StatusText.Text = "Выберите дату не позднее сегодня и вес от 30 до 400 кг.";
            return;
        }
        await RunAsync(async () => { await store.SaveAsync(profileId, date, weight); await RefreshAsync(); });
    }
    private async void Delete_Click(object sender, RoutedEventArgs e)
    {
        if (HistoryGrid.SelectedItem is not WeightMeasurement item) { StatusText.Text = "Выберите измерение."; return; }
        if (MessageBox.Show(this, "Удалить выбранное измерение?", "История веса",
            MessageBoxButton.YesNo, MessageBoxImage.Question, MessageBoxResult.No) != MessageBoxResult.Yes) return;
        await RunAsync(async () => { await store.DeleteAsync(item); await RefreshAsync(); });
    }
    private void Chart_SizeChanged(object sender, SizeChangedEventArgs e) => DrawChart();
    private void DrawChart()
    {
        if (ChartCaption == null) return;
        Chart.Children.Clear();
        if (items.Count == 0) { ChartCaption.Text = "Добавьте первое измерение."; return; }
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
        ChartCaption.Text = $"{items[0].Date:dd.MM.yyyy} — {items[^1].Date:dd.MM.yyyy} · " +
            $"Последний вес: {items[^1].Weight:0.##} кг · Изменение: {items[^1].Weight - items[0].Weight:+0.##;-0.##;0} кг";
    }
}

