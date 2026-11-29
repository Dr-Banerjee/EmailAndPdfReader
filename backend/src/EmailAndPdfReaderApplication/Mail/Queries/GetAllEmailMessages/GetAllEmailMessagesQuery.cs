namespace EmailAndPdfReaderApplication.Mail.Queries.GetAllEmailMessages;

using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderDomain.Models;

public sealed record GetAllEmailMessagesQuery : IQuery<IReadOnlyList<EmailMessage>>;
