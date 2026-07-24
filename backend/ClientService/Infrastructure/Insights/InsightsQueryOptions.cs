namespace ClientService.Infrastructure.Insights;

public sealed class InsightsQueryOptions
{
    public string AppId { get; set; } = string.Empty;
    public string ApiKey { get; set; } = string.Empty;
    public string BaseUrl { get; set; } = "https://api.applicationinsights.io/v1/apps";
}
