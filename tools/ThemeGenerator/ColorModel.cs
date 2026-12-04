using System.Globalization;

namespace AyuMirage.ThemeGenerator;

/// <summary>__VSCOLORTYPE values used by the theme blob format.</summary>
internal enum ColorType : byte
{
    Invalid = 0,
    Raw = 1,
    ColorIndex = 2,
    SysColor = 3,
    VsColor = 4,
    Automatic = 5,
    TrackForeground = 6,
    TrackBackground = 7,
}

/// <summary>An RGBA color, stored in the byte order used by theme blobs (R, G, B, A).</summary>
internal readonly record struct Rgba(byte R, byte G, byte B, byte A = 255)
{
    public static Rgba Parse(string hex)
    {
        var s = hex.TrimStart('#');
        if (s.Length is not (6 or 8))
        {
            throw new FormatException($"Bad color '{hex}'.");
        }

        byte Part(int i) => byte.Parse(s.AsSpan(i, 2), NumberStyles.HexNumber, CultureInfo.InvariantCulture);
        return new Rgba(Part(0), Part(2), Part(4), s.Length == 8 ? Part(6) : (byte)255);
    }

    public Rgba WithAlpha(byte a) => this with { A = a };

    /// <summary>Composites this color (using its alpha) over an opaque background.</summary>
    public Rgba Over(Rgba background)
    {
        var t = A / 255.0;
        byte Mix(byte f, byte b) => (byte)Math.Round(f * t + b * (1 - t));
        return new Rgba(Mix(R, background.R), Mix(G, background.G), Mix(B, background.B));
    }

    /// <summary>Linear interpolation between two colors (alpha included).</summary>
    public static Rgba Lerp(Rgba a, Rgba b, double t)
    {
        byte L(byte x, byte y) => (byte)Math.Round(x + (y - x) * t);
        return new Rgba(L(a.R, b.R), L(a.G, b.G), L(a.B, b.B), L(a.A, b.A));
    }

    public override string ToString() => $"#{R:x2}{G:x2}{B:x2}{A:x2}";
}

/// <summary>One side (background or foreground) of a theme color entry.</summary>
internal readonly record struct ColorValue(ColorType Type, byte B0, byte B1, byte B2, byte B3)
{
    public static ColorValue FromRgba(Rgba c) => new(ColorType.Raw, c.R, c.G, c.B, c.A);

    public bool IsRaw => Type == ColorType.Raw;

    public Rgba Rgba => IsRaw ? new Rgba(B0, B1, B2, B3) : throw new InvalidOperationException("Not a raw color.");

    public override string ToString() => IsRaw ? Rgba.ToString() : $"{Type}:{B0:x2}{B1:x2}{B2:x2}{B3:x2}";
}

internal sealed record ColorEntry(string Name, ColorValue? Background, ColorValue? Foreground);

internal sealed class ColorCategory(Guid id, List<ColorEntry> colors)
{
    public Guid Id { get; } = id;

    public List<ColorEntry> Colors { get; } = colors;
}

/// <summary>A registry key under Themes\{theme} holding one "Data" blob.</summary>
internal sealed class ThemeKey(string name, List<ColorCategory> categories)
{
    public string Name { get; } = name;

    public List<ColorCategory> Categories { get; } = categories;
}
