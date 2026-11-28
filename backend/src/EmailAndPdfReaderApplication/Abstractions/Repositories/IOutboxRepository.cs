namespace EmailAndPdfReaderApplication.Abstractions.Repositories;

using System.Data;
using EmailAndPdfReaderDomain.Models;

public interface IOutboxRepository : IRepository
{
    Task InsertAsync(
        OutboxMessage message,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken);

    // Locks the returned rows until the transaction ends. Rows locked by another sweep are skipped.
    Task<IReadOnlyList<OutboxMessage>> GetUnpublishedAsync(
        int limit,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken);

    Task MarkPublishedAsync(
        Guid id,
        DateTimeOffset publishedAt,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken);
}
