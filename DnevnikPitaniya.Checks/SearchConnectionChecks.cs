using System.Net;
using System.Net.Http;
using DnevnikPitaniya;

internal static class SearchConnectionChecks
{
    public static async Task<int> RunAsync()
    {
        var handler = new Transport();
        using var http = new HttpClient(handler);
        var client = new OpenFoodFactsClient(http);
        var products = await client.SearchAsync("чипсы", CancellationToken.None);
        if (products.Count != 1 || handler.Hosts.Count != 2 ||
            handler.Hosts[0] != "search.openfoodfacts.org" || handler.Hosts[1] != "world.openfoodfacts.org")
            throw new Exception("DNS fallback failed");
        Console.WriteLine("PASS DNS failure switches to official fallback and parses Cyrillic query response");
        await Task.Delay(7100);
        handler.Cancel = true;
        using var cancellation = new CancellationTokenSource();
        handler.CancelAction = cancellation.Cancel;
        int calls = handler.Hosts.Count;
        try { await client.SearchAsync("чипсы", cancellation.Token); throw new Exception("Cancellation swallowed"); }
        catch (OperationCanceledException) { }
        if (handler.Hosts.Count != calls + 1) throw new Exception("Cancellation incorrectly triggers fallback");
        Console.WriteLine("PASS cancelled request does not trigger fallback");
        return 2;
    }
    private sealed class Transport : HttpMessageHandler
    {
        public List<string> Hosts { get; } = [];
        public bool Cancel { get; set; }
        public Action? CancelAction { get; set; }
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken token)
        {
            Hosts.Add(request.RequestUri!.Host);
            if (Cancel) { CancelAction?.Invoke(); throw new OperationCanceledException(token); }
            if (Hosts.Count == 1) throw new HttpRequestException(HttpRequestError.NameResolutionError, "DNS test");
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = new StringContent("""
                {"products":[{"product_name":"Чипсы","brands":"Бренд",
                "nutriments":{"energy-kcal_100g":500,"proteins_100g":5,"fat_100g":25,"carbohydrates_100g":60}}]}
                """) });
        }
    }
}
