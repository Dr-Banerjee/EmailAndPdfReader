namespace EmailAndPdfReaderDomain.Models;

public class EmailMessage
{
    //Id of the email being read, that is applied while storing the message.
    public Guid Id { get; set; }
    //Id of the mailbox the email belongs to
    public Guid MailboxId { get; set; }
    //Id of the email set by the reading library.
    public required string ExternalId { get; set; }
    //Subject of the email
    public required string Subject { get; set; }
    //Email address of the sender
    public required string FromAddress { get; set; }
    //Name of the sender
    public string? FromName { get; set; }
    //Time the email was received
    public DateTimeOffset ReceivedAt { get; set; }
    //Text content of the email body
    public required string BodyText { get; set; }
}
