namespace StoreService.Api;

public sealed record CreateStoreRequest(string Name);

public sealed record SubmissionEventResponse(
    string TransactionId,
    int ListId,
    int ClientId,
    int StoreId,
    IReadOnlyList<string> Products);
