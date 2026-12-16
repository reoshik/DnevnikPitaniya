namespace DnevnikPitaniya;

public abstract class AsyncViewModel : ObservableObject
{
    private bool busy;
    private string status = "";
    public bool IsAvailable => !busy;
    public bool IsBusy { get => busy; set { if (Set(ref busy, value)) { Notify(nameof(IsAvailable)); RefreshCommands(); } } }
    public string Status { get => status; set => Set(ref status, value); }
    protected abstract void RefreshCommands();
    public async Task<bool> RunAsync(Func<Task> action)
    {
        if (busy) return false;
        IsBusy = true;
        try { await action(); return true; }
        catch (Exception ex) { Status = "Не удалось выполнить действие: " + ex.Message; return false; }
        finally { IsBusy = false; }
    }
    protected AsyncCommand Command(Func<Task> action, Func<bool>? canExecute = null) =>
        new(action, () => IsAvailable && (canExecute?.Invoke() ?? true),
            ex => Status = "Не удалось выполнить действие: " + ex.Message);
}
