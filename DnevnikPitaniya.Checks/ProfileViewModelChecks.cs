using DnevnikPitaniya;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

internal static class ProfileViewModelChecks
{
    public static void Run(Action<bool, string> check)
    {
        var original = new UserProfile { Id = 41, Name = "Исходное имя", Age = 30,
            Height = 180, Weight = 80, IsMale = true, Activity = 0, Goal = 1 };
        var dialogs = new FakeDialogs();
        var vm = new ProfileViewModel(original, dialogs);
        bool? closed = null;
        vm.CloseRequested += result => closed = result;
        vm.CalculateCommand.Execute(null);
        check(vm.Result.Contains("2136") && vm.Error == "", "profile automatic calculation");
        vm.WeightText = "81";
        check(vm.Result == "", "profile edits clear stale result");
        vm.NameText = "  Новое имя  ";
        vm.SaveCommand.Execute(null);
        check(closed == true && vm.SavedProfile?.Id == 41 &&
            vm.SavedProfile.Name == "Новое имя" && original.Name == "Исходное имя" &&
            original.Weight == 80, "profile save creates independent model");
        vm.CancelCommand.Execute(null);
        check(closed == false && vm.SavedProfile == null && original.Name == "Исходное имя",
            "profile cancel leaves original unchanged");

        vm.AgeText = "17"; closed = null;
        vm.SaveCommand.Execute(null);
        check(vm.SavedProfile == null && closed == null && vm.Error != "",
            "profile invalid age blocks save");
        vm.AgeText = "30"; vm.HeightText = "abc";
        vm.CalculateCommand.Execute(null);
        check(vm.Result == "" && vm.Error != "", "profile nonnumeric height rejected");
        vm.HeightText = "180"; vm.Goal = -1;
        vm.SaveCommand.Execute(null);
        check(vm.Error != "" && vm.SavedProfile == null, "profile invalid goal rejected");
        vm.Goal = 0; vm.TargetWeightText = "90";
        vm.SaveCommand.Execute(null);
        check(vm.ShowTargetWeight && vm.Error.Contains("меньше"), "profile loss target direction");
        vm.Goal = 2; vm.TargetWeightText = "70";
        vm.SaveCommand.Execute(null);
        check(vm.Error.Contains("больше"), "profile gain target direction");
        vm.TargetWeightText = "85,5";
        vm.SaveCommand.Execute(null);
        check(vm.SavedProfile?.TargetWeight == 85.5m, "profile target accepts comma");

        vm.Goal = 1; vm.ManualNorm = true;
        vm.CustomCaloriesText = "2100"; vm.CustomProteinText = "130";
        vm.CustomFatText = "70"; vm.CustomCarbsText = "230";
        vm.SaveCommand.Execute(null);
        check(vm.SavedProfile?.Calories == 2100 && vm.SavedProfile.Protein == 130 &&
              vm.SavedProfile.TargetWeight == null, "profile manual values and maintenance target");
        vm.CustomCaloriesText = "0";
        vm.SaveCommand.Execute(null);
        check(vm.SavedProfile == null && vm.Error != "", "profile zero manual norm rejected");
        vm.ManualNorm = false;
        vm.SaveCommand.Execute(null);
        check(vm.SavedProfile?.CustomCalories == null && vm.SavedProfile?.Calories == 2148,
            "profile return to automatic norm");

        var low = new ProfileViewModel(new UserProfile {
            Age = 25, Height = 180, Weight = 55, Goal = 0, TargetWeight = 50 }, dialogs);
        dialogs.Confirm = false;
        low.SaveCommand.Execute(null);
        check(dialogs.Calls > 0 && low.SavedProfile == null, "profile declined low-weight confirmation");
        dialogs.Confirm = true;
        low.SaveCommand.Execute(null);
        check(low.SavedProfile?.Weight == 55 && low.SavedProfile.TargetWeight == 50,
            "profile accepted low-weight confirmation");
        var targetLow = new ProfileViewModel(new UserProfile {
            Age = 25, Height = 180, Weight = 70, Goal = 0, TargetWeight = 50 }, dialogs);
        int calls = dialogs.Calls;
        targetLow.CalculateCommand.Execute(null);
        check(dialogs.Calls == calls + 1, "profile low target weight also warns");

        var window = new ProfileWindow(original);
        var actual = (ProfileViewModel)window.DataContext;
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        check(((TextBox)window.FindName("NameBox")).Text == original.Name &&
              ((ComboBox)window.FindName("GoalBox")).SelectedIndex == 1,
            "profile window initial bindings");
        ((TextBox)window.FindName("WeightBox")).Text = "82";
        check(actual.WeightText == "82", "profile window two-way input");
        actual.Goal = 0;
        Dispatcher.CurrentDispatcher.Invoke(() => { }, DispatcherPriority.DataBind);
        check(((StackPanel)window.FindName("TargetWeightPanel")).Visibility == Visibility.Visible,
            "profile window target visibility");
        ((CheckBox)window.FindName("ManualNormBox")).IsChecked = true;
        check(actual.ManualNorm, "profile window manual toggle binding");
        window.Close();
    }
    private sealed class FakeDialogs : IProfileDialogs
    {
        public int Calls { get; private set; }
        public bool Confirm { get; set; } = true;
        public bool ConfirmLowWeight(string reason) { Calls++; return Confirm; }
    }
}
