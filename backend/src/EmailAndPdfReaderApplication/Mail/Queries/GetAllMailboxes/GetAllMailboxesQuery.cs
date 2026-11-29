namespace EmailAndPdfReaderApplication.Mail.Queries.GetAllMailboxes;

using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderDomain.Models;

public sealed record GetAllMailboxesQuery : IQuery<IReadOnlyList<Mailbox>>;
