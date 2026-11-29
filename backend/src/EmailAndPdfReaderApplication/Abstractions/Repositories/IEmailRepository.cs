namespace EmailAndPdfReaderApplication.Abstractions.Repositories;

using System.Data;
using EmailAndPdfReaderDomain.Models;

public interface IEmailRepository : IRepository
{
    Task<Guid> EnsureMailboxAsync(
        string address,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken);

    Task<bool> InsertAsync(
        EmailMessage message,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Mailbox>> GetAllMailboxesAsync(
        IDbConnection connection,
        CancellationToken cancellationToken);

    // Returns every message, including bodyText. Add a page size before this list grows.
    Task<IReadOnlyList<EmailMessage>> GetAllEmailMessagesAsync(
        IDbConnection connection,
        CancellationToken cancellationToken);

    // Returns every summary. Add a page size before this list grows.
    Task<IReadOnlyList<EmailReading>> GetAllEmailReadingsAsync(
        IDbConnection connection,
        CancellationToken cancellationToken);

    Task<EmailReading?> GetEmailReadingByEmailMessageIdAsync(
        Guid emailMessageId,
        IDbConnection connection,
        CancellationToken cancellationToken);

    Task<EmailMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<EmailReading?> GetEmailReadingByEmailMessageIdAsync(
        Guid emailMessageId,
        CancellationToken cancellationToken);

    Task InsertReadingAsync(EmailReading reading, CancellationToken cancellationToken);
}
