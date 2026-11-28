namespace EmailAndPdfReaderInfrastructure.Messaging;

using System.Text.Json;

static class EmailMessagePersistedJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };
}
