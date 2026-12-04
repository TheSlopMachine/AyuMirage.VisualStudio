using System.Text.Json;

namespace AyuMirage.ThemeGenerator;

/// <summary>
/// Ayu Mirage colors, read from Zed's theme file (palette/zed-ayu.json) so the
/// generated theme follows the upstream values instead of hand-copied ones.
/// </summary>
internal sealed class Palette
{
    private readonly Dictionary<string, Rgba> style = new(StringComparer.Ordinal);
    private readonly Dictionary<string, Rgba> syntax = new(StringComparer.Ordinal);

    private Palette()
    {
    }

    public static Palette Load(string zedThemePath, string themeName = "Ayu Mirage")
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(zedThemePath));
        var theme = doc.RootElement.GetProperty("themes").EnumerateArray()
            .Single(t => t.GetProperty("name").GetString() == themeName);
        var styleElement = theme.GetProperty("style");
        var palette = new Palette();
        foreach (var p in styleElement.EnumerateObject())
        {
            if (p.Value.ValueKind == JsonValueKind.String)
            {
                palette.style[p.Name] = Rgba.Parse(p.Value.GetString()!);
            }
        }

        foreach (var p in styleElement.GetProperty("syntax").EnumerateObject())
        {
            if (p.Value.TryGetProperty("color", out var color) && color.ValueKind == JsonValueKind.String)
            {
                palette.syntax[p.Name] = Rgba.Parse(color.GetString()!);
            }
        }

        return palette;
    }

    public Rgba Style(string key) => style.TryGetValue(key, out var c) ? c : throw new KeyNotFoundException($"Zed style key '{key}' missing.");

    public Rgba Syntax(string key) => syntax.TryGetValue(key, out var c) ? c : throw new KeyNotFoundException($"Zed syntax key '{key}' missing.");

    // ---- Surfaces -------------------------------------------------------------------------
    public Rgba EditorBackground => Style("editor.background");          // #242835

    public Rgba Panel => Style("panel.background");                      // #353944

    public Rgba TitleBar => Style("title_bar.background");               // #464a52

    public Rgba ElementHover => Style("element.hover");                    // #43464f

    public Rgba ElementActive => Style("element.active");                 // #53565d

    public Rgba Border => Style("border");                                // #53565d

    public Rgba BorderVariant => Style("border.variant");                 // #43464f

    public Rgba BorderFocused => Style("border.focused");                 // #24556f

    // ---- Text ---------------------------------------------------------------------------
    public Rgba Text => Style("text");                                      // #cccac2

    public Rgba TextMuted => Style("text.muted");                          // #9a9a98

    public Rgba TextPlaceholder => Style("text.placeholder");              // #7b7d7f

    public Rgba Accent => Style("text.accent");                            // #72cffe

    // ---- Status -------------------------------------------------------------------------
    public Rgba Error => Style("error");

    public Rgba ErrorBackground => Style("error.background");

    public Rgba Warning => Style("warning");

    public Rgba WarningBackground => Style("warning.background");

    public Rgba Success => Style("success");

    public Rgba SuccessBackground => Style("success.background");

    public Rgba Info => Style("info");

    public Rgba InfoBackground => Style("info.background");

    public Rgba Hint => Style("hint");

    // ---- Accent hues used when remapping chromatic Visual Studio colors -------------------
    public Rgba Red => Style("terminal.ansi.red");                         // #f18779

    public Rgba Orange => Syntax("enum");                                  // #fead66

    public Rgba Yellow => Style("terminal.ansi.yellow");                   // #fecf72

    public Rgba Green => Style("terminal.ansi.green");                     // #d5fe80

    public Rgba Cyan => Style("terminal.ansi.cyan");                       // #95e5cb

    public Rgba Blue => Style("terminal.ansi.blue");                       // #72cffe

    public Rgba Purple => Syntax("constant");                              // #dfbfff
}
