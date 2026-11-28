namespace EmailAndPdfReaderInfrastructure.Repository;

using System.Data;
using Dapper;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;

public class EmailRepository : IEmailRepository
{
    public async Task<Guid> EnsureMailboxAsync(
        string address,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string insertSql = """
            INSERT INTO emails."mailbox" ("id", "address", "lastReadAt")
            VALUES (@Id, @Address, NULL)
            ON CONFLICT ("address") DO NOTHING;
            """;
        const string selectSql = """
            SELECT "id" FROM emails."mailbox" WHERE "address" = @Address;
            """;

        var mailbox = new { Id = Guid.NewGuid(), Address = address };
        await connection.ExecuteAsync(new CommandDefinition(
            insertSql,
            mailbox,
            transaction,
            cancellationToken: cancellationToken));

        return await connection.QuerySingleAsync<Guid>(new CommandDefinition(
            selectSql,
            mailbox,
            transaction,
            cancellationToken: cancellationToken));
    }

    public async Task InsertAsync(
        EmailMessage message,
        IDbConnection connection,
        IDbTransaction transaction,
        CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO emails."emailMessage" (
                "id", "mailboxId", "externalId", "subject",
                "fromAddress", "fromName", "receivedAt", "bodyText"
            ) VALUES (
                @Id, @MailboxId, @ExternalId, @Subject,
                @FromAddress, @FromName, @ReceivedAt, @BodyText
            )
            ON CONFLICT ("mailboxId", "externalId") DO NOTHING;
            """;

        var command = new CommandDefinition(
            sql,
            message,
            transaction,
            cancellationToken: cancellationToken);

        await connection.ExecuteAsync(command);
    }
}
