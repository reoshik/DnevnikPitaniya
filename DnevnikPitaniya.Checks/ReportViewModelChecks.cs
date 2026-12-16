using DnevnikPitaniya;
using System.IO;
using System.Windows.Controls;
using System.Windows.Threading;

internal static class ReportViewModelChecks
{
    public static void Run(Action<bool, string> check)
    {
        var weights = new FakeWeights();
        var dialogs = new FakeDialogs();
        var vm = new WeightViewModel(21, weights, dialogs);
        vm.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Items.Count == 0 && vm.Caption.Contains("первое"), "weight empty state");
        vm.WeightText = "72,5";
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Items.Count == 1 && vm.Items[0].Weight == 72.5m &&
              weights.ProfileId == 21, "weight save accepts comma and profile");
        vm.WeightText = "73";
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Items.Count == 1 && vm.Items[0].Weight == 73, "weight same-day update");
        int writes = weights.Writes;
        vm.Date = DateTime.Today.AddDays(1);
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(weights.Writes == writes && vm.Status != "", "weight future date rejected");
        vm.Date = DateTime.Today; vm.WeightText = "0";
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(weights.Writes == writes && vm.Items[0].Weight == 73, "weight invalid mass rejected");
        weights.Fail = true; vm.WeightText = "74";
        vm.SaveCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.WeightText == "74" && vm.Items[0].Weight == 73 && vm.IsAvailable,
            "weight failed save preserves input and list");
        vm.SelectedItem = vm.Items[0];
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Items.Count == 1 && vm.SelectedItem != null, "weight failed delete preserves row");
        weights.Fail = false; dialogs.Confirm = false;
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Items.Count == 1, "weight cancel delete");
        dialogs.Confirm = true;
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Items.Count == 0 && !vm.DeleteCommand.CanExecute(null), "weight delete updates state");

        var repository = new FakeStatistics();
        var stats = new StatisticsViewModel(31, repository);
        stats.WeekCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(stats.Start == DateTime.Today.AddDays(-6) && stats.End == DateTime.Today &&
              repository.ProfileId == 31, "statistics weekly period and profile");
        check(stats.Summary.Days.Count == 2 && stats.Summary.Calories == 600 &&
              stats.Summary.AverageCalories == 300, "statistics missing days excluded from average");
        check(stats.Summary.Protein == 30 && stats.Summary.ProteinEnergy == 120 &&
              stats.Summary.FatEnergy == 81, "statistics nutrient energy calculation");
        var saved = stats.Summary;
        repository.Fail = true;
        stats.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(ReferenceEquals(saved, stats.Summary) && stats.Status != "" && stats.IsAvailable,
            "statistics failed load preserves previous summary");
        repository.Fail = false;
        int reads = repository.Reads;
        stats.Start = DateTime.Today; stats.End = DateTime.Today.AddDays(-1);
        stats.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Reads == reads && stats.Status != "", "statistics reversed range rejected");
        stats.Start = DateTime.Today.AddDays(-366); stats.End = DateTime.Today;
        stats.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Reads == reads, "statistics oversized period rejected");
        stats.Start = DateTime.Today; stats.End = DateTime.MaxValue.Date;
        check(stats.ReadExportAsync().GetAwaiter().GetResult() == null, "statistics invalid export range rejected");
        stats.Start = DateTime.Today.AddDays(-1); stats.End = DateTime.Today.AddDays(-1);
        var exported = stats.ReadExportAsync().GetAwaiter().GetResult();
        check(repository.Start == DateTime.Today.AddDays(-1) && exported!.Count == 0,
            "statistics export uses current selection");
        stats.DayCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(stats.Summary.Days.Count == 1 && stats.Summary.Calories == 400,
            "statistics daily summary");
        stats.Start = DateTime.Today.AddYears(-1); stats.End = stats.Start;
        stats.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(stats.Summary.Days.Count == 0 && stats.Summary.AverageCalories == 0 &&
              stats.Summary.MacrosText.Contains("Нет данных"), "statistics empty range has no division by zero");

        var weightWindow = new WeightWindow(21, weights);
        var actualWeight = (WeightViewModel)weightWindow.DataContext;
        actualWeight.WeightText = "75";
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        check(((TextBox)weightWindow.FindName("WeightBox")).Text == "75",
            "weight window input binding");
        actualWeight.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        weightWindow.Close();

        var statisticsWindow = new StatisticsWindow(31, repository);
        var actualStats = (StatisticsViewModel)statisticsWindow.DataContext;
        actualStats.DayCommand.ExecuteAsync().GetAwaiter().GetResult();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        check(((TextBlock)statisticsWindow.FindName("SummaryText")).Text == actualStats.SummaryText &&
              ((DataGrid)statisticsWindow.FindName("DaysGrid")).Items.Count == 1,
            "statistics window summary and table bindings");
        statisticsWindow.Close();
    }

    private sealed class FakeDialogs : IWeightDialogs
    {
        public bool Confirm { get; set; } = true;
        public bool ConfirmDelete(WeightMeasurement item) => Confirm;
    }
    private sealed class FakeWeights : IWeightRepository
    {
        private readonly List<WeightMeasurement> rows = [];
        public bool Fail { get; set; }
        public int Writes { get; private set; }
        public int ProfileId { get; private set; }
        public Task<List<WeightMeasurement>> LoadAsync(int profileId)
        {
            if (Fail) throw new IOException("Simulated load error");
            ProfileId = profileId;
            return Task.FromResult(rows.Select(x => new WeightMeasurement {
                Id = x.Id, Date = x.Date, Weight = x.Weight, UserProfileId = x.UserProfileId }).ToList());
        }
        public Task SaveAsync(int profileId, DateTime date, decimal weight)
        {
            if (Fail) throw new IOException("Simulated save error");
            Writes++; ProfileId = profileId;
            var row = rows.FirstOrDefault(x => x.Date == date);
            if (row == null) rows.Add(new WeightMeasurement {
                Id = rows.Count + 1, Date = date, Weight = weight, UserProfileId = profileId });
            else row.Weight = weight;
            return Task.CompletedTask;
        }
        public Task DeleteAsync(WeightMeasurement item)
        {
            if (Fail) throw new IOException("Simulated delete error");
            rows.RemoveAll(x => x.Id == item.Id);
            return Task.CompletedTask;
        }
    }
    private sealed class FakeStatistics : IStatisticsRepository
    {
        public bool Fail { get; set; }
        public int Reads { get; private set; }
        public int ProfileId { get; private set; }
        public DateTime Start { get; private set; }
        public Task<List<DiaryEntry>> LoadAsync(int profileId, DateTime start, DateTime end)
        {
            if (Fail) throw new IOException("Simulated statistics load error");
            Reads++; ProfileId = profileId; Start = start;
            List<DiaryEntry> entries = [
                new() { Date = DateTime.Today.AddDays(-2), Calories = 200, Protein = 10, Fat = 3, Carbs = 5 },
                new() { Date = DateTime.Today, Calories = 100, Protein = 10, Fat = 3, Carbs = 5 },
                new() { Date = DateTime.Today, Calories = 300, Protein = 10, Fat = 3, Carbs = 5 }];
            return Task.FromResult(entries.Where(x => x.Date >= start && x.Date <= end).ToList());
        }
    }
}
