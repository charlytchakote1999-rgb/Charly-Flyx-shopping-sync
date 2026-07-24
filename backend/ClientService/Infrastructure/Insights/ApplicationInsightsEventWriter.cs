using System.Text.Json;
using ClientService.Application;
using Microsoft.ApplicationInsights;

namespace ClientService.Infrastructure.Insights;

public sealed class ApplicationInsightsEventWriter : IInsightsEventWriter
{
    private readonly TelemetryClient _telemetry;

    public ApplicationInsightsEventWriter(TelemetryClient telemetry) => _telemetry = telemetry;

    // Transforme la soumission en evenement Azure lisible par le service Magasin.
    public Task TrackListSubmittedAsync(ListSubmittedEvent evt, CancellationToken ct)
    {
        // Les proprietes permettent de retrouver la transaction et ses produits.
        var props = new Dictionary<string, string>
        {
            ["TransactionId"] = evt.TransactionId,
            ["ListId"] = evt.ListId.ToString(),
            ["ClientId"] = evt.ClientId.ToString(),
            ["StoreId"] = evt.StoreId.ToString(),
            ["Products"] = JsonSerializer.Serialize(evt.Products)
        };

        // Le nom de l'evenement est le contrat de communication entre les services.
        _telemetry.TrackEvent("ListSubmitted", props);
        return Task.CompletedTask;
    }
}
