namespace DnevnikPitaniya;

public class UserProfile {
    public int Id { get; set; }
    public string Name { get; set; } = "Пользователь";
    public string? PasswordHash { get; set; }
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
    public decimal Calories => NutritionCalculator.Calories(this);
    public decimal Protein => NutritionCalculator.Protein(this);
    public decimal Fat => NutritionCalculator.Fat(this);
    public decimal Carbs => NutritionCalculator.Carbs(this);
}
