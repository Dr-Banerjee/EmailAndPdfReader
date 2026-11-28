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

    Task InsertAsync(
        EmailMessage message,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Mailbox>> GetAllMailboxesAsync(
        IDbConnection connection,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<EmailMessage>> GetAllEmailMessagesAsync(
        IDbConnection connection,
        CancellationToken cancellationToken);
}
