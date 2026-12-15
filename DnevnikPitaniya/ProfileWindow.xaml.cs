using System.Globalization;
using System.Windows;

namespace DnevnikPitaniya;

public partial class ProfileWindow : Window
{
    public UserProfile? SavedProfile { get; private set; }

    public ProfileWindow(UserProfile profile)
    {
        InitializeComponent();
        ManualNormBox.IsChecked = profile.CustomCalories.HasValue;
        CustomCaloriesBox.Text = profile.Calories.ToString();
        CustomProteinBox.Text = profile.Protein.ToString();
        CustomFatBox.Text = profile.Fat.ToString();
        CustomCarbsBox.Text = profile.Carbs.ToString();
        NameBox.Text = profile.Name;
        SexBox.SelectedIndex = profile.IsMale ? 1 : 0;
        AgeBox.Text = profile.Age.ToString();
        HeightBox.Text = profile.Height.ToString();
        WeightBox.Text = profile.Weight.ToString();
        ActivityBox.SelectedIndex = profile.Activity;
        GoalBox.SelectedIndex = profile.Goal;
        TargetWeightBox.Text = profile.TargetWeight?.ToString() ?? "";
    }

    private UserProfile? ReadProfile()
    {
        ErrorText.Text = "";
        if (string.IsNullOrWhiteSpace(NameBox.Text) ||
            !int.TryParse(AgeBox.Text, out int age) || age < 18 || age > 100 ||
            !ReadNumber(HeightBox.Text, out decimal height) || height < 100 || height > 250 ||
            !ReadNumber(WeightBox.Text, out decimal weight) || weight < 30 || weight > 400)
        {
            ErrorText.Text = "Укажите имя, возраст 18–100 лет, рост 100–250 см и вес 30–400 кг.";
            ResultText.Text = "";
            return null;
        }
        decimal? targetWeight = null;
        if (GoalBox.SelectedIndex != 1)
        {
            if (!ReadNumber(TargetWeightBox.Text, out decimal target) ||
                target < 30 || target > 400)
            {
                ErrorText.Text = "Укажите желаемый вес от 30 до 400 кг.";
                ResultText.Text = "";
                return null;
            }
            if ((GoalBox.SelectedIndex == 0 && target >= weight) ||
                (GoalBox.SelectedIndex == 2 && target <= weight))
            {
                ErrorText.Text = GoalBox.SelectedIndex == 0
                    ? "Для похудения желаемый вес должен быть меньше текущего."
                    : "Для набора массы желаемый вес должен быть больше текущего.";
                ResultText.Text = "";
                return null;
            }
            targetWeight = target;
        }
        decimal? customCalories = null, customProtein = null, customFat = null, customCarbs = null;
        if (ManualNormBox.IsChecked == true)
        {
            if (!ReadNumber(CustomCaloriesBox.Text, out decimal kcal) || kcal <= 0 || kcal > 20000 ||
                !ReadNumber(CustomProteinBox.Text, out decimal protein) || protein <= 0 || protein > 2000 ||
                !ReadNumber(CustomFatBox.Text, out decimal fat) || fat <= 0 || fat > 2000 ||
                !ReadNumber(CustomCarbsBox.Text, out decimal carbs) || carbs <= 0 || carbs > 5000)
            {
                ErrorText.Text = "Введите положительные числа: калории до 20 000, белки и жиры до 2 000 г, углеводы до 5 000 г. Это технические пределы ввода, а не рекомендации.";
                ResultText.Text = "";
                return null;
            }
            customCalories = kcal; customProtein = protein; customFat = fat; customCarbs = carbs;
        }
        return new UserProfile
        {
            CustomCalories = customCalories, CustomProtein = customProtein, CustomFat = customFat, CustomCarbs = customCarbs,
            Name = NameBox.Text.Trim(), IsMale = SexBox.SelectedIndex == 1,
            Age = age, Height = height, Weight = weight,
            Activity = ActivityBox.SelectedIndex, Goal = GoalBox.SelectedIndex, TargetWeight = targetWeight
        };
    }

    private void Goal_Changed(object sender, System.Windows.Controls.SelectionChangedEventArgs e)
    {
        if (TargetWeightPanel == null) return;
        TargetWeightPanel.Visibility = GoalBox.SelectedIndex == 1
            ? Visibility.Collapsed : Visibility.Visible;
        ResultText.Text = "";
        ErrorText.Text = "";
    }

    private static bool ReadNumber(string text, out decimal value) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
                         CultureInfo.InvariantCulture, out value);

    private void ShowResult(UserProfile profile) =>
        ResultText.Text = $"{profile.Calories:0} ккал в день\n" +
                          $"Белки: {profile.Protein:0.#} г · Жиры: {profile.Fat:0.#} г · Углеводы: {profile.Carbs:0.#} г";

    private bool ConfirmWeightLoss(UserProfile profile)
    {
        if (profile.Goal != 0) return true;

        decimal heightMeters = profile.Height / 100m;
        decimal bmi = profile.Weight / (heightMeters * heightMeters);
        decimal targetBmi = (profile.TargetWeight ?? profile.Weight) /
                            (heightMeters * heightMeters);
        if (bmi >= 18.5m && targetBmi >= 18.5m) return true;

        string reason = bmi < 18.5m
            ? $"Ваш текущий ИМТ — {bmi:0.0}: вес ниже ориентировочного диапазона."
            : $"При выбранном весе ИМТ составит {targetBmi:0.0}: это ниже ориентировочного диапазона.";
        return MessageBox.Show(
            this,
            reason + "\n\nПри недостаточном весе дальнейшее похудение может привести " +
            "к слабости, потере мышечной массы и нехватке питательных веществ. " +
            "Перед снижением веса лучше обсудить цель с врачом.",
            "Вы уверены, что хотите продолжить?",
            MessageBoxButton.YesNo,
            MessageBoxImage.Warning,
            MessageBoxResult.No) == MessageBoxResult.Yes;
    }
    private void Calculate_Click(object sender, RoutedEventArgs e)
    {
        if (ReadProfile() is { } profile && ConfirmWeightLoss(profile))
            ShowResult(profile);
        else ResultText.Text = "";
    }

    private void Save_Click(object sender, RoutedEventArgs e)
    {
        if (ReadProfile() is not { } profile) return;
        if (!ConfirmWeightLoss(profile)) { ResultText.Text = ""; return; }
        SavedProfile = profile;
        DialogResult = true;
    }
}






