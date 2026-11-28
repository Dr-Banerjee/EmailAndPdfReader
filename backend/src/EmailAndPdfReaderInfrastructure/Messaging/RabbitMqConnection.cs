namespace EmailAndPdfReaderInfrastructure.Messaging;

using Microsoft.Extensions.Options;
using RabbitMQ.Client;

public sealed class RabbitMqConnection : IAsyncDisposable
{
    private readonly IOptions<RabbitMqOptions> _options;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private IConnection? _connection;

    public RabbitMqConnection(IOptions<RabbitMqOptions> options)
    {
        _options = options;
    }

    // Once created, the connection is kept even while IsOpen is false: the client recovers it
    // after a broker restart, and opening a second one here would abandon the first.
    public async Task<IConnection> OpenAsync(CancellationToken cancellationToken)
    {
        if (_connection is not null)
        {
            return _connection;
        }

        await _gate.WaitAsync(cancellationToken);
        try
        {
            if (_connection is not null)
            {
                return _connection;
            }

            var options = _options.Value;
            if (!options.IsConfigured)
            {
                throw new InvalidOperationException(
                    $"RabbitMQ is not configured. Set {RabbitMqOptions.RequiredSettings}.");
            }

            var factory = new ConnectionFactory
            {
                HostName = options.Host!,
                Port = options.Port,
                UserName = options.Username!,
                Password = options.Password!
            };

            _connection = await factory.CreateConnectionAsync(cancellationToken);
            return _connection;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async ValueTask DisposeAsync()
    {
        if (_connection is null)
        {
            return;
        }

        await _connection.CloseAsync();
        _connection.Dispose();
        _connection = null;
    }
}
