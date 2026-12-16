using DnevnikPitaniya;
using System.IO;
using System.Windows.Controls;
using System.Windows.Threading;

internal static class ManagementViewModelChecks
{
    public static void Run(Action<bool, string> check)
    {
        var repository = new FakeProfiles();
        var dialogs = new FakeDialogs();
        var vm = new ProfilesViewModel(1, repository, dialogs);
        vm.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Profiles.Count == 2 && vm.SelectedItem?.Id == 1, "profiles load selects active profile");
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Deletes == 0 && dialogs.DeletePrompts == 0 && vm.Status != "",
            "profiles active profile deletion blocked");
        dialogs.Draft = null;
        vm.CreateCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Creates == 0 && vm.Profiles.Count == 2, "profiles cancel creation");
        repository.Fail = true;
        dialogs.Draft = new UserProfile { Name = "Новый" };
        vm.CreateCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Profiles.Count == 2 && vm.IsAvailable && vm.Status != "",
            "profiles failed creation keeps list");
        repository.Fail = false;
        vm.CreateCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Profiles.Count == 3 && vm.SelectedItem?.Id == 3 && vm.SelectedItem.Name == "Новый",
            "profiles create selects new profile");
        var created = vm.SelectedItem;
        repository.Fail = true;
        vm.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Profiles.Count == 3 && vm.SelectedItem == created,
            "profiles failed refresh preserves selection");
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Profiles.Count == 3 && vm.SelectedItem == created,
            "profiles failed deletion preserves row");
        repository.Fail = false; dialogs.Confirm = false;
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(repository.Deletes == 0 && vm.Profiles.Count == 3, "profiles cancel deletion");
        dialogs.Confirm = true;
        vm.DeleteCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(vm.Profiles.Count == 2 && vm.SelectedItem?.Id == 1,
            "profiles successful deletion returns to active profile");
        vm.SelectedItem = vm.Profiles[1];
        bool? close = null;
        vm.CloseRequested += result => close = result;
        vm.SelectCommand.ExecuteAsync().GetAwaiter().GetResult();
        check(close == true && vm.SelectedProfile?.Id == 2, "profiles selected profile result");
        vm.SelectedItem = null;
        check(!vm.SelectCommand.CanExecute(null) && !vm.DeleteCommand.CanExecute(null),
            "profiles commands disabled without selection");
        vm.IsBusy = true;
        check(!vm.LoadCommand.CanExecute(null) && !vm.CreateCommand.CanExecute(null),
            "profiles busy state disables commands");
        vm.IsBusy = false;

        var settings = new FakeSettings();
        var settingVm = new SettingsViewModel(settings);
        bool? settingsClose = null;
        settingVm.CloseRequested += result => settingsClose = result;
        settingVm.EnergyIndex = 1;
        check(!settings.UseKilojoules, "settings draft does not change stored unit");
        settings.Fail = true;
        settingVm.SaveCommand.Execute(null);
        check(!settings.UseKilojoules && settingVm.EnergyIndex == 1 &&
            settingsClose == null && settingVm.Error != "", "settings failed save keeps draft and original");
        settingVm.CancelCommand.Execute(null);
        check(settingsClose == false && !settings.UseKilojoules, "settings cancel does not save");
        settings.Fail = false; settingsClose = null;
        settingVm.EnergyIndex = -1;
        settingVm.SaveCommand.Execute(null);
        check(settingsClose == null && !settings.UseKilojoules && settingVm.Error != "",
            "settings invalid unit rejected");
        settingVm.EnergyIndex = 1;
        settingVm.SaveCommand.Execute(null);
        check(settings.UseKilojoules && settingsClose == true && settingVm.Error == "",
            "settings successful save closes editor");
        settingVm.EnergyIndex = 0;
        settingVm.SaveCommand.Execute(null);
        check(!settings.UseKilojoules, "settings switch back to kcal");

        var profilesWindow = new ProfilesWindow(1, repository);
        var actual = (ProfilesViewModel)profilesWindow.DataContext;
        actual.LoadCommand.ExecuteAsync().GetAwaiter().GetResult();
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        var list = (ListBox)profilesWindow.FindName("ProfilesList");
        check(list.Items.Count == 2 && ((UserProfile)list.SelectedItem).Id == 1,
            "profiles window list and selection bindings");
        list.SelectedIndex = 1;
        check(actual.SelectedItem?.Id == 2, "profiles window two-way selection");
        profilesWindow.Close();

        var settingsWindow = new SettingsWindow(settings);
        var actualSettings = (SettingsViewModel)settingsWindow.DataContext;
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        var combo = (ComboBox)settingsWindow.FindName("EnergyBox");
        combo.SelectedIndex = 1;
        check(actualSettings.EnergyIndex == 1 && !settings.UseKilojoules,
            "settings window two-way draft binding");
        settingsWindow.Close();
    }

    private sealed class FakeProfiles : IProfilesRepository
    {
        private readonly List<UserProfile> rows = [new() { Id = 1, Name = "Первый" }, new() { Id = 2, Name = "Второй" }];
        public bool Fail { get; set; }
        public int Creates { get; private set; }
        public int Deletes { get; private set; }
        public Task<List<UserProfile>> LoadAsync()
        {
            if (Fail) throw new IOException("Simulated profile load failure");
            return Task.FromResult(rows.ToList());
        }
        public Task CreateAsync(UserProfile profile)
        {
            if (Fail) throw new IOException("Simulated profile save failure");
            Creates++; profile.Id = 3; rows.Add(profile); return Task.CompletedTask;
        }
        public Task DeleteAsync(UserProfile profile)
        {
            if (Fail) throw new IOException("Simulated profile delete failure");
            Deletes++; rows.RemoveAll(x => x.Id == profile.Id); return Task.CompletedTask;
        }
    }
    private sealed class FakeDialogs : IProfilesDialogs
    {
        public UserProfile? Draft { get; set; }
        public bool Confirm { get; set; } = true;
        public int DeletePrompts { get; private set; }
        public UserProfile? CreateProfile() => Draft;
        public bool ConfirmDelete(UserProfile profile) { DeletePrompts++; return Confirm; }
    }
    private sealed class FakeSettings : ISettingsStore
    {
        public bool UseKilojoules { get; private set; }
        public bool Fail { get; set; }
        public void SaveEnergyUnit(bool useKilojoules)
        {
            if (Fail) throw new IOException("Simulated settings write failure");
            UseKilojoules = useKilojoules;
        }
    }
}
