using DnevnikPitaniya;

internal static class OnlineApiChecks
{
    public static async Task RunAsync()
    {
        // Только чтение: тот же поиск, что выполняет пользователь в приложении.
        var client = new OpenFoodFactsClient();
        var result = await client.SearchAsync("Nutella", CancellationToken.None);
        if (result.Count == 0) throw new Exception("Test server returned no products with complete nutrients");
        Console.WriteLine($"PASS live Open Food Facts search: {result.Count} products with complete nutrients");
    }
}
