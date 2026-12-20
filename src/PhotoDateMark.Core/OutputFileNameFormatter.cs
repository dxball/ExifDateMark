using System.Globalization;
using System.Text;

namespace PhotoDateMark.Core;

public sealed record FormattedFileName(
    string Name,
    IReadOnlyList<string> UnknownTokens,
    bool UsedFallback);

/// <summary>
/// Expands a user-supplied output file name format such as
/// "%date_%time_%name_TES-0001_%no". Date/time tokens use the photo's
/// selected EXIF time as recorded (24-hour clock, no time-zone conversion).
/// The output extension is appended by the caller, never by the format.
/// </summary>
public static class OutputFileNameFormatter
{
    public const string DefaultFormat = "%name_timestamp";

    private static readonly HashSet<string> ReservedNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "CON", "PRN", "AUX", "NUL",
        "COM1", "COM2", "COM3", "COM4", "COM5", "COM6", "COM7", "COM8", "COM9",
        "LPT1", "LPT2", "LPT3", "LPT4", "LPT5", "LPT6", "LPT7", "LPT8", "LPT9",
    };

    // Longest tokens first so %name wins over any shorter prefix.
    private static readonly string[] Tokens =
        ["name", "date", "time", "yyyy", "ext", "yy", "MM", "dd", "hh", "mm", "ss", "no"];

    public static FormattedFileName Format(
        string? format,
        string sourcePath,
        DateTime? exifTime,
        int sequenceNumber = 1)
    {
        var usedFallback = string.IsNullOrWhiteSpace(format);
        var effective = usedFallback ? DefaultFormat : format!;
        var unknown = new List<string>();
        var builder = new StringBuilder(effective.Length + 16);
        var name = Path.GetFileNameWithoutExtension(sourcePath);
        var extension = Path.GetExtension(sourcePath).TrimStart('.');

        for (var i = 0; i < effective.Length; i++)
        {
            if (effective[i] != '%')
            {
                builder.Append(effective[i]);
                continue;
            }

            if (i + 1 < effective.Length && effective[i + 1] == '%')
            {
                builder.Append('%');
                i++;
                continue;
            }

            var token = MatchToken(effective, i + 1);
            if (token is null)
            {
                // Unknown token: keep it verbatim and report it so the UI
                // can warn instead of silently dropping user text.
                var end = i + 1;
                while (end < effective.Length && char.IsLetterOrDigit(effective[end]))
                {
                    end++;
                }

                var raw = effective[i..end];
                if (raw.Length > 1 && !unknown.Contains(raw))
                {
                    unknown.Add(raw);
                }

                builder.Append(raw);
                i = end - 1;
                continue;
            }

            i += token.Length;
            if (token == "no")
            {
                // %no = at least 2 digits; %no3/%no4/... set the width.
                var width = 2;
                if (i + 1 < effective.Length && effective[i + 1] is >= '1' and <= '9')
                {
                    width = effective[i + 1] - '0';
                    i++;
                }

                builder.Append(Math.Max(1, sequenceNumber)
                    .ToString(CultureInfo.InvariantCulture)
                    .PadLeft(width, '0'));
                continue;
            }

            builder.Append(token switch
            {
                "name" => name,
                "ext" => extension,
                "date" => exifTime?.ToString("yyyyMMdd", CultureInfo.InvariantCulture) ?? string.Empty,
                "time" => exifTime?.ToString("HHmmss", CultureInfo.InvariantCulture) ?? string.Empty,
                "yyyy" => exifTime?.ToString("yyyy", CultureInfo.InvariantCulture) ?? string.Empty,
                "yy" => exifTime?.ToString("yy", CultureInfo.InvariantCulture) ?? string.Empty,
                "MM" => exifTime?.ToString("MM", CultureInfo.InvariantCulture) ?? string.Empty,
                "dd" => exifTime?.ToString("dd", CultureInfo.InvariantCulture) ?? string.Empty,
                "hh" => exifTime?.ToString("HH", CultureInfo.InvariantCulture) ?? string.Empty,
                "mm" => exifTime?.ToString("mm", CultureInfo.InvariantCulture) ?? string.Empty,
                "ss" => exifTime?.ToString("ss", CultureInfo.InvariantCulture) ?? string.Empty,
                _ => string.Empty,
            });
        }

        var sanitized = Sanitize(builder.ToString());
        if (sanitized.Length == 0 && !usedFallback)
        {
            // e.g. a format of only dots/spaces/invalid characters.
            var fallback = Format(DefaultFormat, sourcePath, exifTime, sequenceNumber);
            return fallback with { UnknownTokens = unknown, UsedFallback = true };
        }

        return new FormattedFileName(sanitized, unknown, usedFallback);
    }

    private static string? MatchToken(string format, int start)
    {
        foreach (var token in Tokens)
        {
            if (start + token.Length <= format.Length &&
                string.CompareOrdinal(format, start, token, 0, token.Length) == 0)
            {
                return token;
            }
        }

        return null;
    }

    private static string Sanitize(string value)
    {
        var builder = new StringBuilder(value.Length);
        foreach (var c in value)
        {
            builder.Append(c is '<' or '>' or ':' or '"' or '/' or '\\' or '|' or '?' or '*'
                || char.IsControl(c)
                ? '_'
                : c);
        }

        // Windows strips trailing dots/spaces; do it explicitly so the
        // preview matches the file that will actually be created.
        var result = builder.ToString().TrimEnd('.', ' ');
        var firstSegment = result.Split('.')[0];
        if (ReservedNames.Contains(firstSegment))
        {
            result = "_" + result;
        }

        return result;
    }
}
