namespace EmailAndPdfReaderInfrastructure.Ollama;

public sealed class OllamaOptions
{
    public const string SectionName = "Ollama";

    public const string RequiredSettings = "Ollama__Uri and Ollama__Model";

    public string? Uri { get; set; }

    public string? Model { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Uri)
        && !string.IsNullOrWhiteSpace(Model);
}
