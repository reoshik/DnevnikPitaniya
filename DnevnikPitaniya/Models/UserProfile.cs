namespace DnevnikPitaniya;

public class UserProfile {
    public int Id { get; set; }
    public string Name { get; set; } = "Пользователь";
    public bool IsMale { get; set; }
    public int Age { get; set; } = 25;
    public decimal Height { get; set; } = 170;
    public decimal Weight { get; set; } = 70;
    public int Activity { get; set; }
    public int Goal { get; set; } = 1;
    public decimal? TargetWeight { get; set; }
    public decimal? CustomCalories { get; set; }
    public decimal? CustomProtein { get; set; }
    public decimal? CustomFat { get; set; }
    public decimal? CustomCarbs { get; set; }
    public string GoalText => new[] { "Похудение", "Поддержание веса", "Набор массы" }[Goal];
    // Миффлин — Сан Жеор; коэффициенты активности и корректировка цели.
    public decimal Calories => CustomCalories ?? Math.Round(
        (10 * Weight + 6.25m * Height - 5 * Age + (IsMale ? 5 : -161)) *
        new[] { 1.2m, 1.375m, 1.55m, 1.725m, 1.9m }[Activity] *
        new[] { 0.85m, 1m, 1.15m }[Goal]);
    public decimal Protein => CustomProtein ?? Math.Round(Calories * 0.25m / 4, 1);
    public decimal Fat => CustomFat ?? Math.Round(Calories * 0.30m / 9, 1);
    public decimal Carbs => CustomCarbs ?? Math.Round(Calories * 0.45m / 4, 1);
}



