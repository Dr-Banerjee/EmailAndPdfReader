namespace EmailAndPdfReaderApplication.Mail.Events;

using MediatR;
using Microsoft.Extensions.Logging;

// Delivery is at-least-once: the same EmailMessageId can arrive more than once.
public sealed class EmailMessagePersistedHandler : INotificationHandler<EmailMessagePersisted>
{
    private readonly ILogger<EmailMessagePersistedHandler> _logger;

    public EmailMessagePersistedHandler(ILogger<EmailMessagePersistedHandler> logger)
    {
        _logger = logger;
    }

    public Task Handle(EmailMessagePersisted notification, CancellationToken cancellationToken)
    {
        _logger.LogInformation(
            "Handling EmailMessagePersisted for {EmailMessageId}.",
            notification.EmailMessageId);
        return Task.CompletedTask;
    }
}
