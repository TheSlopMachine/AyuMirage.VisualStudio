using System.Globalization;
using System.Text;
using System.Text.RegularExpressions;

namespace AyuMirage.ThemeGenerator;

internal sealed record PkgdefThemeBlob(string File, string KeyName, byte[] Data);

/// <summary>Minimal reader/writer for the theme sections of .pkgdef files.</summary>
internal static partial class Pkgdef
{
    [GeneratedRegex(@"^\[\$RootKey\$\\Themes\\\{(?<theme>[0-9A-Fa-f-]{36})\}\\(?<key>[^\]]+)\]\s*$")]
    private static partial Regex ThemeSectionRegex();

    /// <summary>Returns every "Data" blob stored under Themes\{themeId}\&lt;key&gt; in the given pkgdef file.</summary>
    public static IEnumerable<PkgdefThemeBlob> ReadThemeBlobs(string path, Guid themeId)
    {
        var lines = File.ReadAllLines(path);
        for (var i = 0; i < lines.Length; i++)
        {
            var match = ThemeSectionRegex().Match(lines[i]);
            if (!match.Success || Guid.Parse(match.Groups["theme"].Value) != themeId)
            {
                continue;
            }

            for (var j = i + 1; j < lines.Length && !lines[j].StartsWith('['); j++)
            {
                if (!lines[j].StartsWith("\"Data\"=hex:", StringComparison.Ordinal))
                {
                    continue;
                }

                var hex = new StringBuilder(lines[j]["\"Data\"=hex:".Length..]);
                while (hex.Length > 0 && hex[^1] == '\\' && j + 1 < lines.Length)
                {
                    hex.Length--;
                    hex.Append(lines[++j].Trim());
                }

                yield return new PkgdefThemeBlob(path, match.Groups["key"].Value, ParseHex(hex.ToString()));
                break;
            }
        }
    }

    public static string FormatSection(Guid themeId, string keyName, byte[] data)
    {
        var sb = new StringBuilder();
        sb.Append(CultureInfo.InvariantCulture, $"[$RootKey$\\Themes\\{themeId:B}\\{keyName}]\r\n");
        sb.Append("\"Data\"=hex:");
        for (var i = 0; i < data.Length; i++)
        {
            if (i > 0)
            {
                sb.Append(',');
            }

            sb.Append(data[i].ToString("x2", CultureInfo.InvariantCulture));
        }

        sb.Append("\r\n");
        return sb.ToString();
    }

    private static byte[] ParseHex(string s) =>
        s.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => byte.Parse(x, NumberStyles.HexNumber, CultureInfo.InvariantCulture))
            .ToArray();
}
