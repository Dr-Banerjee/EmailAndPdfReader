namespace EmailAndPdfReaderInfrastructure.Messaging;

public sealed class RabbitMqOptions
{
    public const string SectionName = "RabbitMq";

    public const string RequiredSettings =
        "RabbitMq__Host, RabbitMq__Port, RabbitMq__Username, RabbitMq__Password, RabbitMq__Queue, and RabbitMq__DeadLetterQueue";

    public string? Host { get; set; }

    public int Port { get; set; } = 5672;

    public string? Username { get; set; }

    public string? Password { get; set; }

    public string? Queue { get; set; }

    public string? DeadLetterQueue { get; set; } = "email-message-persisted-dead";

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host)
        && Port > 0
        && !string.IsNullOrWhiteSpace(Username)
        && !string.IsNullOrWhiteSpace(Password)
        && !string.IsNullOrWhiteSpace(Queue)
        && !string.IsNullOrWhiteSpace(DeadLetterQueue);
}
