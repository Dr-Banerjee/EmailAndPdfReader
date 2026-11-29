namespace EmailAndPdfReaderInfrastructure.Ollama;

using System.Text;
using EmailAndPdfReaderApplication.Abstractions.Summarization;
using EmailAndPdfReaderDomain.Models;
using Microsoft.Extensions.Options;
using OllamaSharp;
using OllamaSharp.Models;

public sealed class OllamaEmailSummarizer : IEmailSummarizer
{
    private const int MaxBodyLength = 8_000;

    private readonly IOllamaApiClient _client;
    private readonly IOptions<OllamaOptions> _options;

    public OllamaEmailSummarizer(IOllamaApiClient client, IOptions<OllamaOptions> options)
    {
        _client = client;
        _options = options;
    }

    public async Task<EmailSummary> SummarizeAsync(EmailMessage message, CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (!options.IsConfigured)
        {
            throw new InvalidOperationException(
                $"Ollama is not configured. Set {OllamaOptions.RequiredSettings}.");
        }

        var model = options.Model!;
        var text = new StringBuilder();
        var request = new GenerateRequest
        {
            Model = model,
            Prompt = BuildPrompt(message),
            Stream = false
        };

        await foreach (var chunk in _client.GenerateAsync(request, cancellationToken))
        {
            if (chunk?.Response is { Length: > 0 } response)
            {
                text.Append(response);
            }
        }

        var summary = text.ToString().Trim();
        if (summary.Length == 0)
        {
            throw new InvalidOperationException("Ollama returned an empty email summary.");
        }

        return new EmailSummary(summary, model);
    }

    private static string BuildPrompt(EmailMessage message)
    {
        var body = message.BodyText;
        if (body.Length > MaxBodyLength)
        {
            body = body[..MaxBodyLength];
        }

        var from = string.IsNullOrWhiteSpace(message.FromName)
            ? message.FromAddress
            : $"{message.FromName} <{message.FromAddress}>";

        return $"""
            Write a short summary of this email. Use the same language as the email.

            From: {from}
            Subject: {message.Subject}

            {body}
            """;
    }
}
