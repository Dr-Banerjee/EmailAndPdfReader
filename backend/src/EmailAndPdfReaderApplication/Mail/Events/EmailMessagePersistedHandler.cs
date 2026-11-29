namespace EmailAndPdfReaderApplication.Mail.Events;

using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderApplication.Abstractions.Summarization;
using EmailAndPdfReaderDomain.Models;
using MediatR;
using Microsoft.Extensions.Logging;

// Delivery is at-least-once: the same EmailMessageId can arrive more than once.
public sealed class EmailMessagePersistedHandler : INotificationHandler<EmailMessagePersisted>
{
    private readonly IEmailRepository _emails;
    private readonly IEmailSummarizer _summarizer;
    private readonly ILogger<EmailMessagePersistedHandler> _logger;

    public EmailMessagePersistedHandler(
        IEmailRepository emails,
        IEmailSummarizer summarizer,
        ILogger<EmailMessagePersistedHandler> logger)
    {
        _emails = emails;
        _summarizer = summarizer;
        _logger = logger;
    }

    public async Task Handle(EmailMessagePersisted notification, CancellationToken cancellationToken)
    {
        var existing = await _emails.GetEmailReadingByEmailMessageIdAsync(
            notification.EmailMessageId,
            cancellationToken);
        if (existing is not null)
        {
            _logger.LogInformation(
                "Email reading already exists for {EmailMessageId}.",
                notification.EmailMessageId);
            return;
        }

        var message = await _emails.GetByIdAsync(notification.EmailMessageId, cancellationToken);
        if (message is null)
        {
            _logger.LogWarning(
                "Email message {EmailMessageId} was not found. Skipping summary.",
                notification.EmailMessageId);
            return;
        }

        var summary = await _summarizer.SummarizeAsync(message, cancellationToken);
        var reading = new EmailReading
        {
            Id = Guid.NewGuid(),
            EmailMessageId = message.Id,
            Summary = summary.Text,
            ModelName = summary.ModelName,
            ReadAt = DateTimeOffset.UtcNow
        };

        await _emails.InsertReadingAsync(reading, cancellationToken);
        _logger.LogInformation(
            "Stored email reading {EmailReadingId} for {EmailMessageId}.",
            reading.Id,
            notification.EmailMessageId);
    }
}
