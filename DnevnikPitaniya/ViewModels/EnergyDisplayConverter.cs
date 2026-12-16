using System.Globalization;
using System.Windows.Data;
namespace DnevnikPitaniya;

// Одностороннее отображение энергии; обратный ввод обрабатывает ViewModel.
public sealed class EnergyDisplayConverter : IValueConverter
{
    public object Convert(object value, Type targetType, object parameter, CultureInfo culture)
    {
        if (value is not decimal kcal) return value;
        return parameter as string == "per100"
            ? $"{EnergyUnits.Convert(kcal):0.#} {EnergyUnits.Symbol} / 100 г"
            : EnergyUnits.Convert(kcal);
    }
    public object ConvertBack(object value, Type targetType, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
