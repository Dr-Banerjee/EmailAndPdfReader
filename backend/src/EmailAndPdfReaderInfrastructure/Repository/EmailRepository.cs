namespace EmailAndPdfReaderInfrastructure.Repository;

using System.Data;
using Dapper;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;

public class EmailRepository : IEmailRepository
{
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
