namespace EmailAndPdfReaderApplication.Mail.Queries.GetAllEmailReadings;

using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderDomain.Models;

public sealed record GetAllEmailReadingsQuery : IQuery<IReadOnlyList<EmailReading>>;
