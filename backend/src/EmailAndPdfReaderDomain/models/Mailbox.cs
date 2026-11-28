namespace EmailAndPdfReaderDomain.Models;

public class Mailbox
{
    //Id of the mailbox being read.
    public Guid Id { get; set; }
    //Address of the mailbox being read.
    public required string Address { get; set; }
    //The last time the mailbox was read.
    public DateTimeOffset? LastReadAt { get; set; }
}
