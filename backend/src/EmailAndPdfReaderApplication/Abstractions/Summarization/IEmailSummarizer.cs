namespace EmailAndPdfReaderApplication.Abstractions.Summarization;

using EmailAndPdfReaderDomain.Models;

public interface IEmailSummarizer
{
    Task<EmailSummary> SummarizeAsync(EmailMessage message, CancellationToken cancellationToken);
}
