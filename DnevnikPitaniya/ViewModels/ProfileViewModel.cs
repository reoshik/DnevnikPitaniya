using System.Globalization;
namespace DnevnikPitaniya;

public sealed class ProfileViewModel : ObservableObject
{
    private readonly IProfileDialogs dialogs;
    private readonly int originalId;
    private readonly string? passwordHash;
    private readonly bool useKilojoules = AppSettings.Current.UseKilojoules;
    private string nameText, ageText, heightText, weightText, targetWeightText;
    private string customCaloriesText, customProteinText, customFatText, customCarbsText;
    private int sex, activity, goal;
    private bool manualNorm;
    private string error = "", result = "";
    public UserProfile? SavedProfile { get; private set; }
    public event Action<bool>? CloseRequested;
    public RelayCommand CalculateCommand { get; }
    public RelayCommand SaveCommand { get; }
    public RelayCommand CancelCommand { get; }
    public string[] Sexes { get; } = ["Женский", "Мужской"];
    public string[] Activities { get; } =
        ["Минимальная — преимущественно сидячий день",
         "Лёгкая — занятия 1–3 раза в неделю",
         "Средняя — занятия 3–5 раз в неделю",
         "Высокая — занятия 6–7 раз в неделю",
         "Очень высокая — интенсивные нагрузки"];
    public string[] Goals { get; } = ["Похудеть", "Поддерживать вес", "Набрать массу"];
    public bool ShowTargetWeight => Goal != 1;
    public string Error { get => error; private set => Set(ref error, value); }
    public string Result { get => result; private set => Set(ref result, value); }
    public string NameText { get => nameText; set { if (Set(ref nameText, value)) ClearResult(); } }
    public string AgeText { get => ageText; set { if (Set(ref ageText, value)) ClearResult(); } }
    public string HeightText { get => heightText; set { if (Set(ref heightText, value)) ClearResult(); } }
    public string WeightText { get => weightText; set { if (Set(ref weightText, value)) ClearResult(); } }
    public string TargetWeightText { get => targetWeightText; set { if (Set(ref targetWeightText, value)) ClearResult(); } }
    public string CustomCaloriesText { get => customCaloriesText; set { if (Set(ref customCaloriesText, value)) ClearResult(); } }
    public string CustomProteinText { get => customProteinText; set { if (Set(ref customProteinText, value)) ClearResult(); } }
    public string CustomFatText { get => customFatText; set { if (Set(ref customFatText, value)) ClearResult(); } }
    public string CustomCarbsText { get => customCarbsText; set { if (Set(ref customCarbsText, value)) ClearResult(); } }
    public int Sex { get => sex; set { if (Set(ref sex, value)) ClearResult(); } }
    public int Activity { get => activity; set { if (Set(ref activity, value)) ClearResult(); } }
    public int Goal { get => goal; set { if (Set(ref goal, value)) { Notify(nameof(ShowTargetWeight)); ClearResult(); } } }
    public bool ManualNorm { get => manualNorm; set { if (Set(ref manualNorm, value)) ClearResult(); } }

    public ProfileViewModel(UserProfile profile, IProfileDialogs dialogs)
    {
        this.dialogs = dialogs;
        originalId = profile.Id;
        passwordHash = profile.PasswordHash;
        nameText = profile.Name; ageText = profile.Age.ToString();
        heightText = profile.Height.ToString(); weightText = profile.Weight.ToString();
        targetWeightText = profile.TargetWeight?.ToString() ?? "";
        sex = profile.IsMale ? 1 : 0; activity = profile.Activity; goal = profile.Goal;
        manualNorm = profile.CustomCalories.HasValue;
        customCaloriesText = EnergyUnits.Convert(profile.Calories, useKilojoules).ToString();
        customProteinText = profile.Protein.ToString(); customFatText = profile.Fat.ToString();
        customCarbsText = profile.Carbs.ToString();
        CalculateCommand = new RelayCommand(Calculate);
        SaveCommand = new RelayCommand(Save);
        CancelCommand = new RelayCommand(() => { SavedProfile = null; CloseRequested?.Invoke(false); });
    }

    private void ClearResult() { Result = ""; Error = ""; }
    private void Calculate()
    {
        var profile = ReadProfile();
        if (profile == null || !ConfirmWeightLoss(profile)) { Result = ""; return; }
        Result = $"{EnergyUnits.Convert(profile.Calories, useKilojoules):0} {EnergyUnits.SymbolFor(useKilojoules)} в день" + Environment.NewLine +
            $"Белки: {profile.Protein:0.#} г · Жиры: {profile.Fat:0.#} г · Углеводы: {profile.Carbs:0.#} г";
    }
    private void Save()
    {
        SavedProfile = null;
        var profile = ReadProfile();
        if (profile == null || !ConfirmWeightLoss(profile)) { Result = ""; return; }
        SavedProfile = profile;
        CloseRequested?.Invoke(true);
    }
    private static bool ReadNumber(string text, out decimal value) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out value);
    private UserProfile? ReadProfile()
    {
        Error = "";
        if (Sex is < 0 or > 1 || Activity is < 0 or > 4 || Goal is < 0 or > 2 ||
            string.IsNullOrWhiteSpace(NameText) || NameText.Trim().Length > 80 ||
            !int.TryParse(AgeText, out int age) || age < 18 || age > 100 ||
            !ReadNumber(HeightText, out decimal height) || height < 100 || height > 250 ||
            !ReadNumber(WeightText, out decimal weight) || weight < 30 || weight > 400)
        {
            Error = "Укажите имя, возраст 18–100 лет, рост 100–250 см и вес 30–400 кг.";
            Result = "";
            return null;
        }
        decimal? targetWeight = null;
        if (Goal != 1)
        {
            if (!ReadNumber(TargetWeightText, out decimal target) ||
                target < 30 || target > 400)
            {
                Error = "Укажите желаемый вес от 30 до 400 кг.";
                Result = "";
                return null;
            }
            if ((Goal == 0 && target >= weight) ||
                (Goal == 2 && target <= weight))
            {
                Error = Goal == 0
                    ? "Для похудения желаемый вес должен быть меньше текущего."
                    : "Для набора массы желаемый вес должен быть больше текущего.";
                Result = "";
                return null;
            }
            targetWeight = target;
        }
        decimal? customCalories = null, customProtein = null, customFat = null, customCarbs = null;
        if (ManualNorm == true)
        {
            if (!ReadNumber(CustomCaloriesText, out decimal kcal) || kcal <= 0 || kcal > EnergyUnits.Convert(20000, useKilojoules) ||
                !ReadNumber(CustomProteinText, out decimal protein) || protein <= 0 || protein > 2000 ||
                !ReadNumber(CustomFatText, out decimal fat) || fat <= 0 || fat > 2000 ||
                !ReadNumber(CustomCarbsText, out decimal carbs) || carbs <= 0 || carbs > 5000)
            {
                Error = $"Введите положительные числа: энергия до {EnergyUnits.Convert(20000, useKilojoules):0} {EnergyUnits.SymbolFor(useKilojoules)}, белки и жиры до 2 000 г, углеводы до 5 000 г. Это технические пределы ввода, а не рекомендации.";
                Result = "";
                return null;
            }
            customCalories = EnergyUnits.ToKilocalories(kcal, useKilojoules); customProtein = protein; customFat = fat; customCarbs = carbs;
        }
        return new UserProfile
        {
            Id = originalId,
            PasswordHash = passwordHash,
            CustomCalories = customCalories, CustomProtein = customProtein, CustomFat = customFat, CustomCarbs = customCarbs,
            Name = NameText.Trim(), IsMale = Sex == 1,
            Age = age, Height = height, Weight = weight,
            Activity = Activity, Goal = Goal, TargetWeight = targetWeight
        };
    }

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
        return dialogs.ConfirmLowWeight(reason);
    }
}
