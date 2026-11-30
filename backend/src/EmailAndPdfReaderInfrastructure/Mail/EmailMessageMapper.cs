namespace EmailAndPdfReaderInfrastructure.Mail;

using EmailAndPdfReaderDomain.Models;
using MailKit;
using MimeKit;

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
            Subject = EmailContentSanitizer.SanitizeText(message.Subject),
            FromAddress = EmailContentSanitizer.SanitizeText(from?.Address),
            FromName = EmailContentSanitizer.SanitizeOptionalText(from?.Name),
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
        if (string.IsNullOrEmpty(text))
        {
            text = string.IsNullOrEmpty(message.HtmlBody)
                ? string.Empty
                : EmailContentSanitizer.SanitizeHtml(message.HtmlBody);
        }
        else
        {
            text = EmailContentSanitizer.SanitizeText(text);
        }

        if (text.Length <= MaxBodyLength)
        {
            return text;
        }

        return text[..MaxBodyLength];
    }
}
