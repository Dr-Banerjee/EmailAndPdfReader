namespace EmailAndPdfReaderInfrastructure.Mail;

using System.Net;
using Ganss.Xss;
using MimeKit.Text;

static class EmailContentSanitizer
{
    private const int MaxStripPasses = 8;

    private static readonly HashSet<string> ScriptAndStyleTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "script",
        "style",
    };

    private static readonly HashSet<string> HtmlMetadataTags = new(StringComparer.OrdinalIgnoreCase)
    {
        "script",
        "style",
        "title",
    };

    private static readonly string[] StructuralTags =
    [
        "address",
        "article",
        "aside",
        "blockquote",
        "br",
        "caption",
        "center",
        "dd",
        "div",
        "dl",
        "dt",
        "figcaption",
        "figure",
        "footer",
        "h1",
        "h2",
        "h3",
        "h4",
        "h5",
        "h6",
        "header",
        "hr",
        "li",
        "main",
        "nav",
        "ol",
        "p",
        "pre",
        "section",
        "table",
        "tbody",
        "td",
        "tfoot",
        "th",
        "thead",
        "tr",
        "ul",
    ];

    private static readonly HtmlSanitizer PlainTextSanitizer = CreateSanitizer(
        allowStructuralTags: false,
        ScriptAndStyleTags);

    private static readonly HtmlSanitizer HtmlStructureSanitizer = CreateSanitizer(
        allowStructuralTags: true,
        HtmlMetadataTags);

    public static string SanitizeText(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return string.Empty;
        }

        return StripMarkup(value);
    }

    public static string? SanitizeOptionalText(string? value)
    {
        if (string.IsNullOrEmpty(value))
        {
            return null;
        }

        var sanitized = StripMarkup(value);
        return sanitized.Length == 0 ? null : sanitized;
    }

    public static string SanitizeHtml(string html)
    {
        var sanitizedHtml = HtmlStructureSanitizer.Sanitize(html);
        var text = new HtmlToText().Convert(sanitizedHtml);
        return StripMarkup(text);
    }

    private static string StripMarkup(string value)
    {
        if (!value.Contains('<') && !value.Contains('&'))
        {
            return value;
        }

        var current = value;
        for (var pass = 0; pass < MaxStripPasses; pass++)
        {
            var decoded = DecodeSanitized(current);
            if (decoded == current)
            {
                return decoded;
            }

            current = decoded;
        }

        return DecodeSanitized(current)
            .Replace("<", string.Empty, StringComparison.Ordinal)
            .Replace(">", string.Empty, StringComparison.Ordinal);
    }

    private static string DecodeSanitized(string value)
    {
        return WebUtility.HtmlDecode(PlainTextSanitizer.Sanitize(value));
    }

    private static HtmlSanitizer CreateSanitizer(bool allowStructuralTags, HashSet<string> dropContentTags)
    {
        var options = HtmlSanitizerOptions.Empty();
        if (allowStructuralTags)
        {
            foreach (var tag in StructuralTags)
            {
                options.AllowedTags.Add(tag);
            }
        }

        var sanitizer = new HtmlSanitizer(options)
        {
            KeepChildNodes = true,
        };

        sanitizer.RemovingTag += (_, args) =>
        {
            if (!dropContentTags.Contains(args.Tag.LocalName))
            {
                return;
            }

            while (args.Tag.FirstChild is not null)
            {
                args.Tag.RemoveChild(args.Tag.FirstChild);
            }
        };

        return sanitizer;
    }
}
