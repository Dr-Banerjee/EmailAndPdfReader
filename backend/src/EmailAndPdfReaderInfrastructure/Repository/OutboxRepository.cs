namespace EmailAndPdfReaderInfrastructure.Repository;

using System.Data;
using Dapper;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;

public class OutboxRepository : IOutboxRepository
{
    public async Task InsertAsync(
        OutboxMessage message,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO emails."outbox" ("id", "emailMessageId", "createdAt", "publishedAt")
            VALUES (@Id, @EmailMessageId, @CreatedAt, @PublishedAt);
            """;

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            message,
            transaction,
            cancellationToken: cancellationToken));
    }

    public async Task<IReadOnlyList<OutboxMessage>> GetUnpublishedAsync(
        int limit,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT "id", "emailMessageId", "createdAt", "publishedAt"
            FROM emails."outbox"
            WHERE "publishedAt" IS NULL
            ORDER BY "createdAt"
            LIMIT @Limit
            FOR UPDATE SKIP LOCKED;
            """;

        var rows = await connection.QueryAsync<OutboxMessage>(new CommandDefinition(
            sql,
            new { Limit = limit },
            transaction,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task MarkPublishedAsync(
        Guid id,
        DateTimeOffset publishedAt,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            UPDATE emails."outbox"
            SET "publishedAt" = @PublishedAt
            WHERE "id" = @Id;
            """;

        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            new { Id = id, PublishedAt = publishedAt },
            transaction,
            cancellationToken: cancellationToken));
    }
}
