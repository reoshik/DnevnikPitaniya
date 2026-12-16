namespace DnevnikPitaniya;

public sealed class StatisticsViewModel : AsyncViewModel
{
    private readonly int profileId;
    private readonly IStatisticsRepository repository;
    private DateTime? start = DateTime.Today.AddDays(-6), end = DateTime.Today;
    private StatisticsSummary summary = new([]);
    public DateTime? Start { get => start; set => Set(ref start, value); }
    public DateTime? End { get => end; set => Set(ref end, value); }
    public DateTime LoadedStart { get; private set; }
    public DateTime LoadedEnd { get; private set; }
    public StatisticsSummary Summary => summary;
    public string SummaryText => summary.Describe(LoadedStart, LoadedEnd);
    public AsyncCommand LoadCommand { get; }
    public AsyncCommand DayCommand { get; }
    public AsyncCommand WeekCommand { get; }
    public AsyncCommand MonthCommand { get; }
    public StatisticsViewModel(int profileId, IStatisticsRepository repository)
    {
        this.profileId = profileId; this.repository = repository;
        LoadCommand = Command(LoadAsync);
        DayCommand = Command(() => SetPeriodAsync(1));
        WeekCommand = Command(() => SetPeriodAsync(7));
        MonthCommand = Command(() => SetPeriodAsync(30));
    }
    protected override void RefreshCommands()
    {
        LoadCommand?.Refresh(); DayCommand?.Refresh(); WeekCommand?.Refresh(); MonthCommand?.Refresh();
    }
    private Task SetPeriodAsync(int count)
    {
        End = DateTime.Today; Start = DateTime.Today.AddDays(1 - count);
        return LoadAsync();
    }
    private bool ValidPeriod()
    {
        if (Start is not DateTime from || End is not DateTime to || to.Date < from.Date ||
            (to.Date - from.Date).TotalDays > 365 || to.Date == DateTime.MaxValue.Date)
        { Status = "Выберите корректный период: не более 366 дней."; return false; }
        return true;
    }
    private async Task LoadAsync()
    {
        if (!ValidPeriod()) return;
        DateTime from = Start!.Value.Date, to = End!.Value.Date;
        await RunAsync(async () =>
        {
            var data = await repository.LoadAsync(profileId, from, to);
            summary = new StatisticsSummary(data);
            LoadedStart = from; LoadedEnd = to;
            Notify(nameof(Summary)); Notify(nameof(SummaryText));
            Status = "";
        });
    }
    // Экспорт использует текущий выбранный период, даже если ещё не нажата кнопка «Показать».
    public async Task<List<DiaryEntry>?> ReadExportAsync()
    {
        if (!ValidPeriod()) return null;
        return await repository.LoadAsync(profileId, Start!.Value.Date, End!.Value.Date);
    }
}
