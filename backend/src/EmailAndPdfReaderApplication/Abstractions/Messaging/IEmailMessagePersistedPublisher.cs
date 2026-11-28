namespace EmailAndPdfReaderApplication.Abstractions.Messaging;

using EmailAndPdfReaderApplication.Mail.Events;

public interface IEmailMessagePersistedPublisher
{
    Task PublishAsync(EmailMessagePersisted persisted, CancellationToken cancellationToken);
}
