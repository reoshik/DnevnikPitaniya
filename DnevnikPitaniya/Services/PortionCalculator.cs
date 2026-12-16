using System.Globalization;

namespace DnevnikPitaniya;

public static class PortionCalculator
{
    public const string MassError = "Введите массу от 0,0001 до 100 000 г, не более 4 знаков после запятой.";
    public static bool TryMass(string text, out decimal mass) =>
        decimal.TryParse(text.Trim().Replace(',', '.'), NumberStyles.AllowDecimalPoint,
            CultureInfo.InvariantCulture, out mass) && IsValidMass(mass);
    public static bool IsValidMass(decimal mass) =>
        mass >= 0.0001m && mass <= 100000 && decimal.Round(mass, 4) == mass;
    public static PortionNutrition Calculate(ProductInfo product, decimal mass)
    {
        if (!IsValidMass(mass)) throw new ArgumentOutOfRangeException(nameof(mass), MassError);
        return new(product.Calories * mass / 100, product.Protein * mass / 100,
            product.Fat * mass / 100, product.Carbs * mass / 100);
    }
}

public readonly record struct PortionNutrition(decimal Calories, decimal Protein, decimal Fat, decimal Carbs)
{
    public string Describe() => EnergyUnits.Format(Calories) + Environment.NewLine +
        $"Б: {Protein:0.#} г · Ж: {Fat:0.#} г · У: {Carbs:0.#} г";
}
