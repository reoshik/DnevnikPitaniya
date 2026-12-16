using System.Globalization;
namespace DnevnikPitaniya;

public sealed class WeightViewModel : AsyncViewModel
{
    private readonly int profileId;
    private readonly IWeightRepository repository;
    private readonly IWeightDialogs dialogs;
    private DateTime? date = DateTime.Today;
    private string weightText = "";
    private WeightMeasurement? selected;
    private List<WeightMeasurement> items = [];
    public IReadOnlyList<WeightMeasurement> Items => items;
    public IEnumerable<WeightMeasurement> History => items.AsEnumerable().Reverse();
    public DateTime Today => DateTime.Today;
    public DateTime? Date { get => date; set => Set(ref date, value); }
    public string WeightText { get => weightText; set => Set(ref weightText, value); }
    public WeightMeasurement? SelectedItem { get => selected; set { if (Set(ref selected, value)) RefreshCommands(); } }
    public string Caption => items.Count == 0 ? "Добавьте первое измерение." :
        $"{items[0].Date:dd.MM.yyyy} — {items[^1].Date:dd.MM.yyyy} · " +
        $"Последний вес: {items[^1].Weight:0.##} кг · Изменение: {items[^1].Weight - items[0].Weight:+0.##;-0.##;0} кг";
    public AsyncCommand LoadCommand { get; }
    public AsyncCommand SaveCommand { get; }
    public AsyncCommand DeleteCommand { get; }

    public WeightViewModel(int profileId, IWeightRepository repository, IWeightDialogs dialogs)
    {
        this.profileId = profileId; this.repository = repository; this.dialogs = dialogs;
        LoadCommand = Command(() => RunAsync(RefreshAsync));
        SaveCommand = Command(SaveAsync);
        DeleteCommand = Command(DeleteAsync, () => SelectedItem != null);
    }
    protected override void RefreshCommands()
    {
        LoadCommand?.Refresh(); SaveCommand?.Refresh(); DeleteCommand?.Refresh();
    }
    private async Task RefreshAsync()
    {
        var data = await repository.LoadAsync(profileId);
        items = data.OrderBy(x => x.Date).ToList();
        SelectedItem = null;
        Notify(nameof(Items)); Notify(nameof(History)); Notify(nameof(Caption));
        Status = "";
    }
    private async Task SaveAsync()
    {
        if (Date is not DateTime day || day.Date > Today ||
            !decimal.TryParse(WeightText.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out decimal weight) || weight < 30 || weight > 400)
        { Status = "Выберите дату не позднее сегодня и вес от 30 до 400 кг."; return; }
        await RunAsync(async () =>
        {
            await repository.SaveAsync(profileId, day.Date, weight);
            Status = "Измерение сохранено. Обновление списка…";
            try { await RefreshAsync(); }
            catch (Exception ex) { Status = "Измерение сохранено, но список не обновлён: " + ex.Message; }
        });
    }
    private async Task DeleteAsync()
    {
        if (SelectedItem is not { } item || !dialogs.ConfirmDelete(item)) return;
        await RunAsync(async () =>
        {
            await repository.DeleteAsync(item);
            items = items.Where(x => x.Id != item.Id).ToList();
            SelectedItem = null;
            Notify(nameof(Items)); Notify(nameof(History)); Notify(nameof(Caption));
            Status = "Измерение удалено.";
        });
    }
}
