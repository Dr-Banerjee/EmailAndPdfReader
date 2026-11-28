namespace EmailAndPdfReaderApplication.Mail.Queries.GetEmailReadingByEmailMessageId;

using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderDomain.Models;

public sealed record GetEmailReadingByEmailMessageIdQuery(Guid EmailMessageId) : IQuery<EmailReading?>;
