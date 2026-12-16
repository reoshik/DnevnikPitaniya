using Xunit;

namespace DnevnikPitaniya.Tests;

public sealed class NutritionTests
{
    private static UserProfile Profile(int goal = 1) => new()
    { IsMale = true, Age = 30, Height = 180, Weight = 80, Activity = 0, Goal = goal };

    [Fact(DisplayName = "Норма для поддержания веса — 2136 ккал")]
    public void MaintenanceCalories() => Assert.Equal(2136m, NutritionCalculator.Calories(Profile()));

    [Fact(DisplayName = "Цель «Похудеть» уменьшает норму до 1816 ккал")]
    public void WeightLossCalories() => Assert.Equal(1816m, NutritionCalculator.Calories(Profile(0)));

    [Fact(DisplayName = "Цель «Набрать массу» увеличивает норму до 2456 ккал")]
    public void WeightGainCalories() => Assert.Equal(2456m, NutritionCalculator.Calories(Profile(2)));

    [Fact(DisplayName = "Ручная норма 2000 ккал: Б 125 г, Ж 66,7 г, У 225 г")]
    public void ManualCaloriesAndMacros()
    {
        var profile = Profile(); profile.CustomCalories = 2000;
        Assert.Equal(2000m, profile.Calories);
        Assert.Equal(125m, profile.Protein);
        Assert.Equal(66.7m, profile.Fat);
        Assert.Equal(225m, profile.Carbs);
    }

    [Fact(DisplayName = "Порция 150 г: показатели на 100 г умножаются на 1,5")]
    public void PortionCalculation()
    {
        var result = PortionCalculator.Calculate(new ProductInfo("Продукт", 100, 10, 2, 15), 150);
        Assert.Equal(new PortionNutrition(150, 15, 3, 22.5m), result);
    }

    [Fact(DisplayName = "Нулевая масса порции отклоняется")]
    public void ZeroMassRejected() => Assert.Throws<ArgumentOutOfRangeException>(() =>
        PortionCalculator.Calculate(new ProductInfo("Продукт", 100, 10, 2, 15), 0));

    [Fact(DisplayName = "Отрицательная масса порции отклоняется")]
    public void NegativeMassRejected() => Assert.Throws<ArgumentOutOfRangeException>(() =>
        PortionCalculator.Calculate(new ProductInfo("Продукт", 100, 10, 2, 15), -10));

    [Fact(DisplayName = "Избыточная точность массы не приводит к скрытому округлению")]
    public void ExcessiveMassPrecisionRejected() => Assert.Throws<ArgumentOutOfRangeException>(() =>
        PortionCalculator.Calculate(new ProductInfo("Продукт", 100, 10, 2, 15), 0.00001m));
}
