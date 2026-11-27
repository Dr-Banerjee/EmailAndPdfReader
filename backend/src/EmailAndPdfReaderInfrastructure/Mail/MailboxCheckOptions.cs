namespace EmailAndPdfReaderInfrastructure.Mail;

public sealed class MailboxCheckOptions
{
    public const string SectionName = "Mailbox";

    public string? Host { get; set; }

    public int Port { get; set; } = 993;

    public string? Username { get; set; }

    public string? Password { get; set; }

    public bool IsConfigured =>
        !string.IsNullOrWhiteSpace(Host)
        && Port > 0
        && !string.IsNullOrWhiteSpace(Username)
        && !string.IsNullOrWhiteSpace(Password);
}
