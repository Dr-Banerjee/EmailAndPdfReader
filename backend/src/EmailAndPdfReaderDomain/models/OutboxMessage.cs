namespace EmailAndPdfReaderDomain.Models;

public class OutboxMessage
{
    //Id of the outbox row.
    public Guid Id { get; set; }
    //Id of the stored email the event is about.
    public Guid EmailMessageId { get; set; }
    //The time the row was written, in the same transaction as the email.
    public DateTimeOffset CreatedAt { get; set; }
    //The time the event reached the broker. Null until published.
    public DateTimeOffset? PublishedAt { get; set; }
}
