namespace EmailAndPdfReaderApplication.Mail.Events;

using MediatR;

public sealed record EmailMessagePersisted(Guid EmailMessageId) : INotification;
