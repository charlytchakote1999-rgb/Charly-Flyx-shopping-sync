using System.Net.Http.Headers;
using System.Text.Json;
using ClientService.Application;
using Microsoft.Extensions.Options;

namespace ClientService.Infrastructure.Insights;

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

    // Recherche le resultat que le magasin a publie pour une transaction precise.
    public async Task<ListProcessedEvent?> GetProcessedEventByTransactionIdAsync(string transactionId, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(_options.AppId) || string.IsNullOrWhiteSpace(_options.ApiKey))
        {
            _logger.LogWarning("Insights query settings are missing.");
            return null;
        }

        // Azure filtre le type d'evenement; le TransactionId est filtre localement apres lecture.
        var filter = Uri.EscapeDataString("customEvent/name eq 'ListProcessed'");
        var url = $"{_options.BaseUrl}/{_options.AppId}/events/customEvents?$filter={filter}";

        using var request = new HttpRequestMessage(HttpMethod.Get, url);
        request.Headers.Add("x-api-key", _options.ApiKey);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));

        using var response = await _httpClient.SendAsync(request, ct);
        if (!response.IsSuccessStatusCode)
        {
            _logger.LogWarning("App Insights query failed with status {StatusCode}", response.StatusCode);
            return null;
        }

        // Convertit la reponse JSON Azure en objet metier ListProcessedEvent.
        using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var doc = await JsonDocument.ParseAsync(stream, cancellationToken: ct);

        if (!doc.RootElement.TryGetProperty("value", out var value) || value.GetArrayLength() == 0)
        {
            return null;
        }

        foreach (var item in value.EnumerateArray())
        {
            var dims = item.TryGetProperty("customDimensions", out var rootDimensions)
                ? rootDimensions
                : item.GetProperty("customEvent").GetProperty("customDimensions");

            if (dims.GetProperty("TransactionId").GetString() != transactionId) continue;

            var listId = int.Parse(dims.GetProperty("ListId").GetString() ?? "0");
            var storeId = int.Parse(dims.GetProperty("StoreId").GetString() ?? "0");
            var bought = JsonSerializer.Deserialize<List<string>>(dims.GetProperty("BoughtProducts").GetString() ?? "[]") ?? new List<string>();
            return new ListProcessedEvent(transactionId, listId, storeId, bought, item.GetProperty("timestamp").GetDateTime());
        }

        return null;
    }
}
