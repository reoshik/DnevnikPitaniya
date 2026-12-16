namespace DnevnikPitaniya;

public sealed class SettingsViewModel : ObservableObject
{
    private readonly ISettingsStore store;
    private int energyIndex;
    private string error = "";
    public string[] EnergyUnits { get; } = ["Килокалории — ккал", "Килоджоули — кДж"];
    public int EnergyIndex { get => energyIndex; set { if (Set(ref energyIndex, value)) Error = ""; } }
    public string Error { get => error; private set => Set(ref error, value); }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public event Action<bool>? CloseRequested;
    public SettingsViewModel(ISettingsStore store)
    {
        this.store = store;
        energyIndex = store.UseKilojoules ? 1 : 0;
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(() => CloseRequested?.Invoke(false));
    }
    private void Save()
    {
        if (EnergyIndex is < 0 or > 1) { Error = "Выберите единицы энергии."; return; }
        try
        {
            store.SaveEnergyUnit(EnergyIndex == 1);
            Error = "";
            CloseRequested?.Invoke(true);
        }
        catch (Exception ex) { Error = "Не удалось сохранить настройки: " + ex.Message; }
    }
}
