namespace EmailAndPdfReaderInfrastructure.Messaging;

using System.Text.Json;
using EmailAndPdfReaderApplication.Mail.Events;
using MediatR;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;
using RabbitMQ.Client.Events;

public sealed class EmailMessagePersistedConsumer : BackgroundService
{
    private static readonly TimeSpan RetryDelay = TimeSpan.FromSeconds(5);

    private readonly RabbitMqConnection _connection;
    private readonly IOptions<RabbitMqOptions> _options;
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<EmailMessagePersistedConsumer> _logger;

    public EmailMessagePersistedConsumer(
        RabbitMqConnection connection,
        IOptions<RabbitMqOptions> options,
        IServiceScopeFactory scopeFactory,
        ILogger<EmailMessagePersistedConsumer> logger)
    {
        _connection = connection;
        _options = options;
        _scopeFactory = scopeFactory;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        if (!_options.Value.IsConfigured)
        {
            _logger.LogWarning(
                "Email persisted consumer skipped. Set {RequiredSettings}.",
                RabbitMqOptions.RequiredSettings);
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            try
            {
                await ConsumeAsync(stoppingToken);
                return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception exception)
            {
                _logger.LogError(exception, "Email persisted consumer failed. Retrying.");
                await Task.Delay(RetryDelay, stoppingToken);
            }
        }
    }

    private async Task ConsumeAsync(CancellationToken stoppingToken)
    {
        var connection = await _connection.OpenAsync(stoppingToken);
        var channel = await connection.CreateChannelAsync(new CreateChannelOptions(false, false), stoppingToken);
        try
        {
            var options = _options.Value;
            await RabbitMqTopology.DeclareAsync(channel, options, stoppingToken);
            await channel.BasicQosAsync(
                prefetchSize: 0,
                prefetchCount: 1,
                global: false,
                cancellationToken: stoppingToken);

            var consumer = new AsyncEventingBasicConsumer(channel);
            consumer.ReceivedAsync += (_, delivery) => OnReceivedAsync(channel, delivery);
            await channel.BasicConsumeAsync(options.Queue!, autoAck: false, consumer, stoppingToken);

            try
            {
                await Task.Delay(Timeout.Infinite, stoppingToken);
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
            }
        }
        finally
        {
            await channel.DisposeAsync();
        }
    }

    private async Task OnReceivedAsync(IChannel channel, BasicDeliverEventArgs delivery)
    {
        EmailMessagePersisted? persisted;
        try
        {
            persisted = JsonSerializer.Deserialize<EmailMessagePersisted>(
                delivery.Body.Span,
                EmailMessagePersistedJson.Options);
        }
        catch (JsonException exception)
        {
            _logger.LogError(exception, "Email persisted event could not be read. Sending it to the dead-letter queue.");
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        if (persisted is null)
        {
            _logger.LogWarning("Email persisted event had an empty body. Sending it to the dead-letter queue.");
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: false);
            return;
        }

        try
        {
            await using var scope = _scopeFactory.CreateAsyncScope();
            var publisher = scope.ServiceProvider.GetRequiredService<IPublisher>();
            await publisher.Publish(persisted, delivery.CancellationToken);
            await channel.BasicAckAsync(delivery.DeliveryTag, multiple: false);
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Email persisted event handling failed.");
            await channel.BasicNackAsync(delivery.DeliveryTag, multiple: false, requeue: true);
        }
    }
}
