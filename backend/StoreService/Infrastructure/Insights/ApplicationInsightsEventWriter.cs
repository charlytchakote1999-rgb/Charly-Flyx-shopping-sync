using System.Text.Json;
using Microsoft.ApplicationInsights;
using StoreService.Application;

namespace StoreService.Infrastructure.Insights;

public sealed class ApplicationInsightsEventWriter : IInsightsEventWriter
{
    private readonly TelemetryClient _telemetry;

    public ApplicationInsightsEventWriter(TelemetryClient telemetry) => _telemetry = telemetry;

    // Publie les produits achetes afin que le Client puisse mettre a jour sa liste.
    public Task TrackListProcessedAsync(ListProcessedEvent evt, CancellationToken ct)
    {
        // Les proprietes sont relues par le service Client grace au TransactionId.
        var props = new Dictionary<string, string>
        {
            ["TransactionId"] = evt.TransactionId,
            ["ListId"] = evt.ListId.ToString(),
            ["StoreId"] = evt.StoreId.ToString(),
            ["BoughtProducts"] = JsonSerializer.Serialize(evt.BoughtProducts)
        };

        _telemetry.TrackEvent("ListProcessed", props);
        return Task.CompletedTask;
    }
}
