using System.Net.Http.Headers;
using System.Text.Json;
using Microsoft.Extensions.Options;
using StoreService.Application;

namespace StoreService.Infrastructure.Insights;

public sealed class ApplicationInsightsReader : IInsightsReader
{
    private readonly HttpClient _httpClient;
    private readonly InsightsQueryOptions _options;
    private readonly ILogger<ApplicationInsightsReader> _logger;

    public ApplicationInsightsReader(HttpClient httpClient, IOptions<InsightsQueryOptions> options, ILogger<ApplicationInsightsReader> logger)
    {
        _httpClient = httpClient;
        _options = options.Value;
        _logger = logger;
    }

    // Retrouve une soumission precise grace au TransactionId partage par les deux services.
    public async Task<ListSubmittedEvent?> GetSubmittedEventByTransactionIdAsync(string transactionId, CancellationToken ct) =>
        (await QueryManyAsync(ct)).FirstOrDefault(item => item.TransactionId == transactionId);

    public async Task<List<ListSubmittedEvent>> GetSubmittedEventsByStoreIdAsync(int storeId, CancellationToken ct) =>
        (await QueryManyAsync(ct)).Where(item => item.StoreId == storeId).ToList();

    private async Task<List<ListSubmittedEvent>> QueryManyAsync(CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.AppId) || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            _logger.LogWarning("Insights query settings are missing.");
            return new List<ListSubmittedEvent>();
        }

        // Demande a Azure tous les evenements de soumission; les filtres StoreId et TransactionId sont appliques en C#.
        var encodedFilter = Uri.EscapeDataString("customEvent/name eq 'ListSubmitted'");
        var url = $"{_options.BaseUrl}/{_options.AppId}/events/customEvents?$filter={encodedFilter}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("x-api-key", _options.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("App Insights query failed with status {StatusCode}", response.StatusCode);
            return new List<ListSubmittedEvent>();
        }

        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (!doc.RootElement.TryGetProperty("value", out var value) || value.GetArrayLength() == 0)
        {
            return new List<ListSubmittedEvent>();
        }

        // Convertit chaque evenement JSON Azure en objet utilisable par la logique Magasin.
        var output = new List<ListSubmittedEvent>();
        foreach (var item in value.EnumerateArray())
        {
            var dims = item.TryGetProperty("customDimensions", out var rootDimensions)
                ? rootDimensions
                : item.GetProperty("customEvent").GetProperty("customDimensions");
            var tx = dims.GetProperty("TransactionId").GetString() ?? string.Empty;
            var listId = int.Parse(dims.GetProperty("ListId").GetString() ?? "0");
            var clientId = int.Parse(dims.GetProperty("ClientId").GetString() ?? "0");
            var storeId = int.Parse(dims.GetProperty("StoreId").GetString() ?? "0");
            var productsJson = dims.GetProperty("Products").GetString() ?? "[]";
            var products = JsonSerializer.Deserialize<List<string>>(productsJson) ?? new List<string>();

            output.Add(new ListSubmittedEvent(tx, listId, clientId, storeId, products));
        }

        return output;
    }
}
