using System.Collections;
using System.Globalization;
using System.Windows.Data;

namespace DnevnikPitaniya;

public sealed class MealSummaryConverter : IMultiValueConverter
{
    public object Convert(object[] values, Type targetType, object parameter, CultureInfo culture)
    {
        var entries = (values.FirstOrDefault() as IEnumerable)?.OfType<DiaryEntry>().ToArray() ?? [];
        return new PortionNutrition(entries.Sum(x => x.Calories), entries.Sum(x => x.Protein),
            entries.Sum(x => x.Fat), entries.Sum(x => x.Carbs)).Describe();
    }
    public object[] ConvertBack(object value, Type[] targetTypes, object parameter, CultureInfo culture) =>
        throw new NotSupportedException();
}
