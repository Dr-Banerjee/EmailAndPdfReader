namespace EmailAndPdfReaderInfrastructure.Mail;

using EmailAndPdfReaderDomain.Models;
using MailKit;
using MimeKit;
using MimeKit.Text;

static class EmailMessageMapper
{
    public const int MaxBodyLength = 32_000;

    public static EmailMessage Map(MimeMessage message, UniqueId uid, DateTimeOffset receivedAt)
    {
        var from = message.From.Mailboxes.FirstOrDefault();

        return new EmailMessage
        {
            Id = Guid.NewGuid(),
            MailboxId = Guid.Empty,
            ExternalId = MessageIdOrUid(message, uid),
            Subject = message.Subject ?? string.Empty,
            FromAddress = from?.Address ?? string.Empty,
            FromName = string.IsNullOrEmpty(from?.Name) ? null : from.Name,
            ReceivedAt = receivedAt,
            BodyText = PlainBody(message),
        };
    }

    private static string MessageIdOrUid(MimeMessage message, UniqueId uid)
    {
        var messageId = message.MessageId?.Trim();
        if (!string.IsNullOrEmpty(messageId))
        {
            return messageId;
        }

        return uid.ToString();
    }

    private static string PlainBody(MimeMessage message)
    {
        var text = message.TextBody;
        if (string.IsNullOrEmpty(text) && !string.IsNullOrEmpty(message.HtmlBody))
        {
            text = new HtmlToText().Convert(message.HtmlBody);
        }

        text ??= string.Empty;
        if (text.Length <= MaxBodyLength)
        {
            return text;
        }

        return text[..MaxBodyLength];
    }
}
