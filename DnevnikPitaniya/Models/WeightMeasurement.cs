namespace DnevnikPitaniya;
public class WeightMeasurement
{
    public int Id { get; set; }
    public int UserProfileId { get; set; }
    public DateTime Date { get; set; }
    public decimal Weight { get; set; }
}
