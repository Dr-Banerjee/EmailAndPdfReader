namespace EmailAndPdfReaderInfrastructure.Repository;

using System.Data;
using Dapper;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;
using EmailAndPdfReaderInfrastructure.DbContext;

public class EmailRepository : IEmailRepository
{
    private readonly EmailAndPdfReaderDbContext? _dbContext;

    // UnitOfWork creates this and passes its own connection.
    public EmailRepository()
    {
    }

    public EmailRepository(EmailAndPdfReaderDbContext dbContext)
    {
        _dbContext = dbContext;
    }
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

    public async Task<bool> InsertAsync(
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

        var inserted = await connection.ExecuteAsync(command);
        return inserted == 1;
    }

    public async Task<IReadOnlyList<Mailbox>> GetAllMailboxesAsync(
        IDbConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT "id", "address", "lastReadAt"
            FROM emails."mailbox"
            ORDER BY "address";
            """;

        var rows = await connection.QueryAsync<Mailbox>(new CommandDefinition(
            sql,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<EmailMessage>> GetAllEmailMessagesAsync(
        IDbConnection connection,
        CancellationToken cancellationToken)
    {
        // Returns every message, including bodyText, ordered by receivedAt. Add LIMIT before this list grows.
        const string sql = """
            SELECT "id", "mailboxId", "externalId", "subject",
                   "fromAddress", "fromName", "receivedAt", "bodyText"
            FROM emails."emailMessage"
            ORDER BY "receivedAt" DESC;
            """;

        var rows = await connection.QueryAsync<EmailMessage>(new CommandDefinition(
            sql,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<IReadOnlyList<EmailReading>> GetAllEmailReadingsAsync(
        IDbConnection connection,
        CancellationToken cancellationToken)
    {
        // Returns every summary, ordered by readAt. Add LIMIT before this list grows.
        const string sql = """
            SELECT "id", "emailMessageId", "summary", "modelName", "readAt"
            FROM emails."emailReading"
            ORDER BY "readAt" DESC;
            """;

        var rows = await connection.QueryAsync<EmailReading>(new CommandDefinition(
            sql,
            cancellationToken: cancellationToken));

        return rows.ToList();
    }

    public async Task<EmailReading?> GetEmailReadingByEmailMessageIdAsync(
        Guid emailMessageId,
        IDbConnection connection,
        CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT "id", "emailMessageId", "summary", "modelName", "readAt"
            FROM emails."emailReading"
            WHERE "emailMessageId" = @EmailMessageId;
            """;

        return await connection.QuerySingleOrDefaultAsync<EmailReading>(new CommandDefinition(
            sql,
            new { EmailMessageId = emailMessageId },
            cancellationToken: cancellationToken));
    }

    public async Task<EmailMessage?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        const string sql = """
            SELECT "id", "mailboxId", "externalId", "subject",
                   "fromAddress", "fromName", "receivedAt", "bodyText"
            FROM emails."emailMessage"
            WHERE "id" = @Id;
            """;

        using var connection = OpenConnection();
        return await connection.QuerySingleOrDefaultAsync<EmailMessage>(new CommandDefinition(
            sql,
            new { Id = id },
            cancellationToken: cancellationToken));
    }

    public async Task<EmailReading?> GetEmailReadingByEmailMessageIdAsync(
        Guid emailMessageId,
        CancellationToken cancellationToken)
    {
        using var connection = OpenConnection();
        return await GetEmailReadingByEmailMessageIdAsync(
            emailMessageId,
            connection,
            cancellationToken);
    }

    public async Task InsertReadingAsync(EmailReading reading, CancellationToken cancellationToken)
    {
        const string sql = """
            INSERT INTO emails."emailReading" (
                "id", "emailMessageId", "summary", "modelName", "readAt"
            ) VALUES (
                @Id, @EmailMessageId, @Summary, @ModelName, @ReadAt
            )
            ON CONFLICT ("emailMessageId") DO NOTHING;
            """;

        using var connection = OpenConnection();
        using var transaction = connection.BeginTransaction();
        await connection.ExecuteAsync(new CommandDefinition(
            sql,
            reading,
            transaction,
            cancellationToken: cancellationToken));
        transaction.Commit();
    }

    private IDbConnection OpenConnection()
    {
        if (_dbContext is null)
        {
            throw new InvalidOperationException(
                "EmailRepository was created without a database context.");
        }

        var connection = _dbContext.CreateConnection();
        try
        {
            connection.Open();
            return connection;
        }
        catch
        {
            connection.Dispose();
            throw;
        }
    }
}
