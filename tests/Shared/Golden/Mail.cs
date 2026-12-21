using System.Text;
using System.Text.Json.Nodes;
using System.Text.RegularExpressions;

namespace Acme.OrderDesk.Testing;

/// <summary>
/// Reads the .eml files the site drops in its mail pickup folder: who it went to, the subject and
/// the HTML body, decoded.
/// </summary>
internal static class Mail
{
    private static readonly Regex EncodedWord = new(@"=\?([^?]+)\?([BbQq])\?([^?]*)\?=", RegexOptions.CultureInvariant);
    private static readonly Regex LeadingDot = new(@"^\.", RegexOptions.Multiline | RegexOptions.CultureInvariant);

    /// <param name="path">The .eml file.</param>
    /// <param name="dotsDoubled">True for a file .NET Framework wrote, which doubles a dot that starts a line.</param>
    public static JsonObject Read(string path, bool dotsDoubled)
    {
        string text = File.ReadAllText(path, Encoding.Latin1);
        int split = text.IndexOf("\r\n\r\n", StringComparison.Ordinal);
        string head = split < 0 ? text : text[..split];
        string body = split < 0 ? "" : text[(split + 4)..];

        // The site writes the file as SMTP sends a message: .NET Framework doubles a dot that starts
        // a line (RFC 5321, 4.5.2), and a mail server takes the first dot off again. So does this
        // reader. Where a line starts depends on where a long line of the body was wrapped, and that
        // moves with the length of the time written in the body, so a dot left doubled moved with
        // the time of day. .NET 10 does not double the dot, so a file it wrote is read as it is.
        if (dotsDoubled) body = LeadingDot.Replace(body, "");

        var headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        string? last = null;
        foreach (string line in head.Split("\r\n"))
        {
            if (line.Length > 0 && (line[0] == ' ' || line[0] == '\t') && last != null)
            {
                headers[last] += " " + line.Trim();
                continue;
            }
            int colon = line.IndexOf(':');
            if (colon <= 0) continue;
            last = line[..colon].Trim();
            headers[last] = line[(colon + 1)..].Trim();
        }

        string contentType = headers.GetValueOrDefault("Content-Type") ?? "text/plain; charset=us-ascii";
        Match charset = Regex.Match(contentType, @"charset=""?([^"";\s]+)""?", RegexOptions.IgnoreCase);
        Encoding encoding = Encoding.GetEncoding(charset.Success ? charset.Groups[1].Value : "us-ascii");
        string transfer = (headers.GetValueOrDefault("Content-Transfer-Encoding") ?? "7bit").ToLowerInvariant();
        byte[] bytes = transfer switch
        {
            "quoted-printable" => QuotedPrintable(body, underscoreIsSpace: false),
            "base64" => Convert.FromBase64String(Regex.Replace(body, @"\s", "")),
            _ => Encoding.Latin1.GetBytes(body),
        };

        return new JsonObject
        {
            ["from"] = Words(headers.GetValueOrDefault("From") ?? ""),
            ["to"] = Words(headers.GetValueOrDefault("To") ?? ""),
            ["subject"] = Words(headers.GetValueOrDefault("Subject") ?? ""),
            ["contentType"] = contentType,
            ["body"] = encoding.GetString(bytes),
        };
    }

    /// <summary>Decodes RFC 2047 encoded words, such as =?utf-8?B?...?=, in a header.</summary>
    private static string Words(string header)
    {
        // White space between two encoded words is not part of the text.
        string joined = Regex.Replace(header, @"\?=\s+=\?", "?==?");
        return EncodedWord.Replace(joined, m =>
        {
            Encoding encoding = Encoding.GetEncoding(m.Groups[1].Value);
            byte[] bytes = m.Groups[2].Value is "B" or "b"
                ? Convert.FromBase64String(m.Groups[3].Value)
                : QuotedPrintable(m.Groups[3].Value, underscoreIsSpace: true);
            return encoding.GetString(bytes);
        });
    }

    private static byte[] QuotedPrintable(string text, bool underscoreIsSpace)
    {
        var bytes = new List<byte>(text.Length);
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            if (c == '=' && i + 2 < text.Length + 1)
            {
                if (i + 2 < text.Length && text[i + 1] == '\r' && text[i + 2] == '\n')
                {
                    i += 2;                     // a soft line break
                    continue;
                }
                if (i + 1 < text.Length && text[i + 1] == '\n')
                {
                    i += 1;
                    continue;
                }
                if (i + 2 < text.Length && Uri.IsHexDigit(text[i + 1]) && Uri.IsHexDigit(text[i + 2]))
                {
                    bytes.Add(Convert.ToByte(text.Substring(i + 1, 2), 16));
                    i += 2;
                    continue;
                }
            }
            bytes.Add(underscoreIsSpace && c == '_' ? (byte)' ' : (byte)c);
        }
        return bytes.ToArray();
    }
}
