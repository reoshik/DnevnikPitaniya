using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace DnevnikPitaniya;

public interface IOnlineProductSearch
{
    Task<IReadOnlyList<ProductInfo>> SearchAsync(string query, CancellationToken cancellationToken);
}

public sealed class OpenFoodFactsClient : IOnlineProductSearch
{
    private static readonly HttpClient Http = CreateHttp();
    private static readonly SemaphoreSlim Gate = new(1, 1);
    private static DateTimeOffset nextSearch;
    private readonly HttpClient http;
    private readonly Uri server;
    public OpenFoodFactsClient(HttpClient? http = null, Uri? server = null)
    {
        this.http = http ?? Http;
        this.server = server ?? new Uri("https://search.openfoodfacts.org/");
        if (this.server.Scheme != Uri.UriSchemeHttps) throw new ArgumentException("Для API требуется HTTPS.");
    }
    private static HttpClient CreateHttp()
    {
        var http = new HttpClient { Timeout = TimeSpan.FromSeconds(20), MaxResponseContentBufferSize = 4 * 1024 * 1024 };
        http.DefaultRequestHeaders.UserAgent.ParseAdd("DnevnikPitaniya/1.0 (+https://github.com/reoshik/DnevnikPitaniya)");
        return http;
    }
    public async Task<IReadOnlyList<ProductInfo>> SearchAsync(string query, CancellationToken cancellationToken)
    {
        query = query.Trim();
        if (query.Length is < 2 or > 80) throw new ArgumentException("Введите от 2 до 80 символов для поиска.");
        // API разрешает не более 10 поисков в минуту. Запрос выполняется только по кнопке.
        await ReserveAsync(false, cancellationToken);
        var url = new Uri(server, "search?page_size=24" +
            "&fields=product_name,product_name_ru,brands,image_front_small_url,nutriments&q=" + Uri.EscapeDataString(query));
        var fallback = new Uri("https://world.openfoodfacts.org/cgi/search.pl?search_simple=1&action=process&json=1&page_size=24" +
            "&fields=product_name,product_name_ru,brands,image_front_small_url,nutriments&search_terms=" + Uri.EscapeDataString(query));
        Uri[] addresses = server.Host == "search.openfoodfacts.org" ? [url, fallback] : [url];
        Exception? failure = null;
        for (int attempt = 0; attempt < addresses.Length; attempt++)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (attempt > 0) await ReserveAsync(true, cancellationToken);
            try
            {
                using var response = await http.GetAsync(addresses[attempt], cancellationToken);
                if (response.StatusCode == HttpStatusCode.TooManyRequests)
                    throw new InvalidOperationException("Сервис ограничил частоту запросов. Повторите поиск через минуту.");
                if (!response.IsSuccessStatusCode)
                    throw new HttpRequestException($"Сервис вернул HTTP {(int)response.StatusCode}.", null, response.StatusCode);
                return Parse(await response.Content.ReadAsStringAsync(cancellationToken));
            }
            catch (OperationCanceledException ex) when (!cancellationToken.IsCancellationRequested) { failure = ex; }
            catch (HttpRequestException ex) { failure = ex; }
            catch (JsonException ex) { failure = ex; }
        }
        throw new HttpRequestException("Не удалось подключиться к интернет-каталогу и резервному адресу. " +
            "Проверьте интернет и доступность Open Food Facts в браузере. Локальный каталог продолжает работать.", failure);
    }
    private static async Task ReserveAsync(bool wait, CancellationToken token)
    {
        while (true)
        {
            await Gate.WaitAsync(token);
            TimeSpan delay;
            try
            {
                delay = nextSearch - DateTimeOffset.UtcNow;
                if (delay <= TimeSpan.Zero) { nextSearch = DateTimeOffset.UtcNow.AddSeconds(7); return; }
                if (!wait) throw new InvalidOperationException("Подождите несколько секунд перед следующим поиском.");
            }
            finally { Gate.Release(); }
            await Task.Delay(delay, token);
        }
    }
    public static IReadOnlyList<ProductInfo> Parse(string json)
    {
        using var doc = JsonDocument.Parse(json);
        if (doc.RootElement.ValueKind != JsonValueKind.Object ||
            (!doc.RootElement.TryGetProperty("hits", out var products) && !doc.RootElement.TryGetProperty("products", out products)) ||
            products.ValueKind != JsonValueKind.Array)
            throw new JsonException("Missing products array");
        static string Text(JsonElement item, string name) => item.TryGetProperty(name, out var value) &&
            value.ValueKind == JsonValueKind.String ? value.GetString()?.Trim() ?? "" : "";
        static string Brand(JsonElement item)
        {
            string label = Text(item, "brands");
            if (label.Length > 0) return label;
            if (!item.TryGetProperty("brands", out var brands) || brands.ValueKind != JsonValueKind.Array) return "";
            return string.Join(", ", brands.EnumerateArray().Where(x => x.ValueKind == JsonValueKind.String).Select(x =>
            {
                string tag = x.GetString() ?? "";
                int colon = tag.IndexOf(':');
                return CultureInfo.InvariantCulture.TextInfo.ToTitleCase(colon >= 0 ? tag[(colon + 1)..] : tag);
            }).Where(x => x.Length > 0).Distinct());
        }
        static bool Number(JsonElement item, string name, out decimal value)
        {
            value = 0;
            if (!item.TryGetProperty(name, out var element)) return false;
            return element.ValueKind == JsonValueKind.Number ? element.TryGetDecimal(out value) :
                element.ValueKind == JsonValueKind.String && decimal.TryParse(element.GetString(),
                    NumberStyles.Float, CultureInfo.InvariantCulture, out value);
        }
        var result = new List<ProductInfo>();
        foreach (var item in products.EnumerateArray())
        {
            if (item.ValueKind != JsonValueKind.Object || !item.TryGetProperty("nutriments", out var n) ||
                n.ValueKind != JsonValueKind.Object) continue;
            string name = Text(item, "product_name_ru");
            if (name.Length == 0) name = Text(item, "product_name");
            if (!Number(n, "energy-kcal_100g", out decimal kcal))
            {
                if (!Number(n, "energy-kj_100g", out decimal kj) && !Number(n, "energy_100g", out kj)) continue;
                kcal = kj / 4.184m;
            }
            if (name.Length == 0 || kcal < 0 || kcal > 1000 ||
                !Number(n, "proteins_100g", out decimal p) || p < 0 || p > 100 ||
                !Number(n, "fat_100g", out decimal f) || f < 0 || f > 100 ||
                !Number(n, "carbohydrates_100g", out decimal c) || c < 0 || c > 100 || p + f + c > 100) continue;
            string photo = Text(item, "image_front_small_url");
            result.Add(new ProductInfo(name, decimal.Round(kcal, 4), p, f, c) {
                Brand = Brand(item), PhotoUrl = Uri.TryCreate(photo, UriKind.Absolute, out var uri) &&
                    uri.Scheme == Uri.UriSchemeHttps ? photo : null });
        }
        return result.GroupBy(x => (x.Name.ToUpperInvariant(), x.Brand.ToUpperInvariant()))
            .Select(g => g.OrderByDescending(x => x.PhotoUrl != null).First()).ToArray();
    }
}
