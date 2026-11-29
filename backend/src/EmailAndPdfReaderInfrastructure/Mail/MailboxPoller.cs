namespace EmailAndPdfReaderInfrastructure.Mail;

using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderDomain.Models;
using EmailAndPdfReaderInfrastructure.UnitOfWorkImplementation;
using MailKit;
using MailKit.Net.Imap;
using MailKit.Search;
using MailKit.Security;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public sealed class MailboxPoller : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromMinutes(5);

    private readonly IOptions<MailboxCheckOptions> _options;
    private readonly ILogger<MailboxPoller> _logger;
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private DateTimeOffset _deliveredAfter;

    public MailboxPoller(
        IOptions<MailboxCheckOptions> options,
        ILogger<MailboxPoller> logger,
        IUnitOfWorkFactory unitOfWorkFactory)
    {
        _options = options;
        _logger = logger;
        _unitOfWorkFactory = unitOfWorkFactory;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _deliveredAfter = DateTimeOffset.UtcNow;
        await CheckAsync(stoppingToken);

        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await CheckAsync(stoppingToken);
        }
    }

    private async Task CheckAsync(CancellationToken cancellationToken)
    {
        var options = _options.Value;
        if (options.Host is not { Length: > 0 } host
            || options.Username is not { Length: > 0 } username
            || options.Password is not { Length: > 0 } password
            || options.Port <= 0)
        {
            _logger.LogWarning(
                "Mailbox check skipped. Set Mailbox__Host, Mailbox__Port, Mailbox__Username, and Mailbox__Password.");
            return;
        }

        var windowStart = _deliveredAfter;
        var windowEnd = DateTimeOffset.UtcNow;

        try
        {
            var messages = await FetchNewMessagesAsync(host, options.Port, username, password, windowStart, cancellationToken);
            if (messages.Count > 0)
            {
                await SaveAsync(username, messages, cancellationToken);
            }

            _deliveredAfter = windowEnd;
            _logger.LogInformation("Mailbox check found {Count} new messages.", messages.Count);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Mailbox check failed.");
        }
    }

    private async Task SaveAsync(
        string mailboxAddress,
        IReadOnlyList<EmailMessage> messages,
        CancellationToken cancellationToken)
    {
        using var unitOfWork = (UnitOfWork)_unitOfWorkFactory.CreateUnitOfWork();
        var repository = (IEmailRepository)unitOfWork.ResolveRepository("EmailRepository");
        var outboxRepository = (IOutboxRepository)unitOfWork.ResolveRepository("OutboxRepository");
        var mailboxId = await repository.EnsureMailboxAsync(
            mailboxAddress,
            unitOfWork.Connection,
            unitOfWork.Transaction,
            cancellationToken);

        // One INSERT per message. Replace with a single multi-row INSERT when a check can contain a large batch.
        foreach (var message in messages)
        {
            message.MailboxId = mailboxId;
            var inserted = await repository.InsertAsync(
                message,
                unitOfWork.Connection,
                unitOfWork.Transaction,
                cancellationToken);
            if (inserted)
            {
                await outboxRepository.InsertAsync(
                    new OutboxMessage
                    {
                        Id = Guid.NewGuid(),
                        EmailMessageId = message.Id,
                        CreatedAt = DateTimeOffset.UtcNow
                    },
                    unitOfWork.Connection,
                    unitOfWork.Transaction,
                    cancellationToken);
            }
        }

        unitOfWork.Commit();
    }

    private static async Task<IReadOnlyList<EmailMessage>> FetchNewMessagesAsync(
        string host,
        int port,
        string username,
        string password,
        DateTimeOffset deliveredAfter,
        CancellationToken cancellationToken)
    {
        using var client = new ImapClient();
        await client.ConnectAsync(host, port, SecureSocketOptions.SslOnConnect, cancellationToken);
        try
        {
            await client.AuthenticateAsync(username, password, cancellationToken);
            await client.Inbox.OpenAsync(FolderAccess.ReadOnly, cancellationToken);

            // IMAP SINCE is a calendar date, so the time comparison happens on the fetched dates.
            var uids = await client.Inbox.SearchAsync(
                SearchQuery.DeliveredAfter(deliveredAfter.UtcDateTime),
                cancellationToken);

            if (uids.Count == 0)
            {
                return [];
            }

            var summaries = await client.Inbox.FetchAsync(
                uids,
                MessageSummaryItems.UniqueId | MessageSummaryItems.InternalDate,
                cancellationToken);

            var messages = new List<EmailMessage>();
            // One GetMessageAsync per message. Download the bodies in the FetchAsync above when a check can contain a large batch.
            foreach (var summary in summaries.OrderBy(summary => summary.InternalDate))
            {
                if (summary.InternalDate is not DateTimeOffset receivedAt || receivedAt <= deliveredAfter)
                {
                    continue;
                }

                var mime = await client.Inbox.GetMessageAsync(summary.UniqueId, cancellationToken);
                messages.Add(EmailMessageMapper.Map(mime, summary.UniqueId, receivedAt));
            }

            return messages;
        }
        finally
        {
            if (client.IsConnected)
            {
                await client.DisconnectAsync(true, cancellationToken);
            }
        }
    }
}
