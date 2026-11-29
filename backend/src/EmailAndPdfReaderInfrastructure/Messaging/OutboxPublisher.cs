namespace EmailAndPdfReaderInfrastructure.Messaging;

using EmailAndPdfReaderApplication.Abstractions.IUnitOfWork;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderApplication.Abstractions.Repositories;
using EmailAndPdfReaderApplication.Mail.Events;
using EmailAndPdfReaderInfrastructure.UnitOfWorkImplementation;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

public sealed class OutboxPublisher : BackgroundService
{
    private static readonly TimeSpan Interval = TimeSpan.FromSeconds(5);
    private const int BatchSize = 50;

    private readonly IOptions<RabbitMqOptions> _options;
    private readonly IUnitOfWorkFactory _unitOfWorkFactory;
    private readonly IEmailMessagePersistedPublisher _publisher;
    private readonly ILogger<OutboxPublisher> _logger;

    public OutboxPublisher(
        IOptions<RabbitMqOptions> options,
        IUnitOfWorkFactory unitOfWorkFactory,
        IEmailMessagePersistedPublisher publisher,
        ILogger<OutboxPublisher> logger)
    {
        _options = options;
        _unitOfWorkFactory = unitOfWorkFactory;
        _publisher = publisher;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Value.IsConfigured)
        {
            _logger.LogWarning(
                "Outbox publisher skipped. Set {RequiredSettings}.",
                RabbitMqOptions.RequiredSettings);
            return;
        }

        await SweepAsync(stoppingToken);

        using var timer = new PeriodicTimer(Interval);
        while (await timer.WaitForNextTickAsync(stoppingToken))
        {
            await SweepAsync(stoppingToken);
        }
    }

    // Publishes before marking a row sent. If marking fails after a publish, the next sweep publishes
    // the same event again, so consumers must tolerate duplicates.
    private async Task SweepAsync(CancellationToken cancellationToken)
    {
        try
        {
            using var unitOfWork = (UnitOfWork)_unitOfWorkFactory.CreateUnitOfWork();
            var repository = (IOutboxRepository)unitOfWork.ResolveRepository("OutboxRepository");
            var pending = await repository.GetUnpublishedAsync(
                BatchSize,
                unitOfWork.Connection,
                unitOfWork.Transaction,
                cancellationToken);

            if (pending.Count == 0)
            {
                return;
            }

            var published = 0;
            Exception? publishFailure = null;
            foreach (var message in pending)
            {
                try
                {
                    await _publisher.PublishAsync(new EmailMessagePersisted(message.EmailMessageId), cancellationToken);
                }
                catch (Exception exception) when (exception is not OperationCanceledException)
                {
                    publishFailure = exception;
                    break;
                }

                await repository.MarkPublishedAsync(
                    message.Id,
                    DateTimeOffset.UtcNow,
                    unitOfWork.Connection,
                    unitOfWork.Transaction,
                    cancellationToken);
                published++;
            }

            unitOfWork.Commit();

            if (publishFailure is not null)
            {
                _logger.LogWarning(
                    publishFailure,
                    "Outbox published {Published} of {Pending} events before the broker failed. Retrying in {Interval}.",
                    published,
                    pending.Count,
                    Interval);
                return;
            }

            _logger.LogInformation("Outbox published {Published} events.", published);
        }
        catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
        {
            throw;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Outbox sweep failed.");
        }
    }
}
