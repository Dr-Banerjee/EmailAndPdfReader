namespace EmailAndPdfReaderInfrastructure.Messaging;

using RabbitMQ.Client;

// Publisher and consumer both declare through here. A declare whose arguments differ from the
// existing queue makes the broker close the channel, so the arguments must exist in one place.
static class RabbitMqTopology
{
    public static async Task DeclareAsync(
        IChannel channel,
        RabbitMqOptions options,
        CancellationToken cancellationToken)
    {
        var deadLetterQueue = options.DeadLetterQueue!;

        await channel.QueueDeclareAsync(
            queue: deadLetterQueue,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum"
            },
            passive: false,
            noWait: false,
            cancellationToken: cancellationToken);

        // Quorum queues dead-letter a message after the default delivery limit (20) instead of requeueing forever.
        await channel.QueueDeclareAsync(
            queue: options.Queue!,
            durable: true,
            exclusive: false,
            autoDelete: false,
            arguments: new Dictionary<string, object?>
            {
                ["x-queue-type"] = "quorum",
                ["x-dead-letter-exchange"] = string.Empty,
                ["x-dead-letter-routing-key"] = deadLetterQueue
            },
            passive: false,
            noWait: false,
            cancellationToken: cancellationToken);
    }
}
