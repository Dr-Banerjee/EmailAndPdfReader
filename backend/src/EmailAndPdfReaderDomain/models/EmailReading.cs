namespace EmailAndPdfReaderDomain.Models;

public class EmailReading
{
    //Id of the reading summary being stored.
    public Guid Id { get; set; }
    //Id of the email being summarised
    public Guid EmailMessageId { get; set; }
    //The summary of the email.
    public required string Summary { get; set; }
    //The model used to generate the summary.
    public required string ModelName { get; set; }
    //The time the summary was generated.
    public DateTimeOffset ReadAt { get; set; }
}
