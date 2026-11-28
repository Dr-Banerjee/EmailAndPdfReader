namespace EmailAndPdfReaderInfrastructure.Messaging;

using System.Text.Json;
using EmailAndPdfReaderApplication.Abstractions.Messaging;
using EmailAndPdfReaderApplication.Mail.Events;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using RabbitMQ.Client;

public sealed class RabbitMqEmailMessagePersistedPublisher : IEmailMessagePersistedPublisher, IAsyncDisposable
{
    private readonly RabbitMqConnection _connection;
    private readonly IOptions<RabbitMqOptions> _options;
    private readonly ILogger<RabbitMqEmailMessagePersistedPublisher> _logger;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IChannel? _channel;

    public RabbitMqEmailMessagePersistedPublisher(
        RabbitMqConnection connection,
        IOptions<RabbitMqOptions> options,
        ILogger<RabbitMqEmailMessagePersistedPublisher> logger)
    {
        _connection = connection;
        _options = options;
        _logger = logger;
    }

    // Returns once the broker has confirmed the message. Throws PublishException on a broker nack
    // or when the message cannot be routed to a queue.
    public async Task PublishAsync(EmailMessagePersisted persisted, CancellationToken cancellationToken)
    {
        if (!_options.Value.IsConfigured)
        {
            _logger.LogWarning(
                "Email persisted event skipped. Set {RequiredSettings}.",
                RabbitMqOptions.RequiredSettings);
            return;
        }

        var body = JsonSerializer.SerializeToUtf8Bytes(persisted, EmailMessagePersistedJson.Options);
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var channel = await GetChannelAsync(cancellationToken);
            await channel.BasicPublishAsync(
                exchange: string.Empty,
                routingKey: _options.Value.Queue!,
                mandatory: true,
                basicProperties: new BasicProperties { Persistent = true },
                body: body,
                cancellationToken: cancellationToken);
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_channel is not null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }
    }

    private async Task<IChannel> GetChannelAsync(CancellationToken cancellationToken)
    {
        if (_channel is { IsOpen: true })
        {
            return _channel;
        }

        if (_channel is not null)
        {
            await _channel.DisposeAsync();
            _channel = null;
        }

        var connection = await _connection.OpenAsync(cancellationToken);
        var channel = await connection.CreateChannelAsync(
            new CreateChannelOptions(
                publisherConfirmationsEnabled: true,
                publisherConfirmationTrackingEnabled: true),
            cancellationToken);
        try
        {
            await RabbitMqTopology.DeclareAsync(channel, _options.Value, cancellationToken);
        }
        catch
        {
            await channel.DisposeAsync();
            throw;
        }

        _channel = channel;
        return _channel;
    }
}
