namespace DnevnikPitaniya;

public record DaySummary(DateTime Date, decimal Calories, decimal Protein, decimal Fat, decimal Carbs);
public sealed class StatisticsSummary
{
    public List<DaySummary> Days { get; }
    public decimal Calories => Days.Sum(x => x.Calories);
    public decimal Protein => Days.Sum(x => x.Protein);
    public decimal Fat => Days.Sum(x => x.Fat);
    public decimal Carbs => Days.Sum(x => x.Carbs);
    public decimal AverageCalories => Days.Count == 0 ? 0 : Calories / Days.Count;
    public double ProteinEnergy => (double)(Protein * 4);
    public double FatEnergy => (double)(Fat * 9);
    public double CarbsEnergy => (double)(Carbs * 4);
    public string MacrosText
    {
        get
        {
            decimal energy = Protein * 4 + Fat * 9 + Carbs * 4;
            return energy == 0 ? "Нет данных о БЖУ." :
                $"Белки: {Protein:0.#} г ({Protein * 4 / energy:P0}) · " +
                $"Жиры: {Fat:0.#} г ({Fat * 9 / energy:P0}) · Углеводы: {Carbs:0.#} г ({Carbs * 4 / energy:P0})";
        }
    }
    public StatisticsSummary(IEnumerable<DiaryEntry> entries) =>
        Days = entries.GroupBy(x => x.Date.Date).OrderBy(g => g.Key)
            .Select(g => new DaySummary(g.Key, g.Sum(x => x.Calories), g.Sum(x => x.Protein),
                g.Sum(x => x.Fat), g.Sum(x => x.Carbs))).ToList();
    public string Describe(DateTime start, DateTime end) => Days.Count == 0 ? "За выбранный период записей нет." :
        $"{start:dd.MM.yyyy} — {end:dd.MM.yyyy}" + Environment.NewLine +
        $"Заполнено дней: {Days.Count} из {(end.Date - start.Date).Days + 1} · Всего: {EnergyUnits.Format(Calories)}" +
        Environment.NewLine + $"Среднее за заполненный день: {EnergyUnits.Format(AverageCalories)}";
}
