namespace AyuMirage.ThemeGenerator;

/// <summary>
/// Generic remapping of Visual Studio Dark colors onto the Ayu Mirage palette.
/// Neutral greys are moved onto a cool Ayu ramp (by grey level); chromatic colors
/// keep their role (lightness) but take the nearest Ayu hue.
/// </summary>
internal sealed class ColorMapper
{
    private readonly Palette p;
    private readonly (int Level, Rgba Color)[] ramp;

    public ColorMapper(Palette palette)
    {
        p = palette;

        // Anchors: Visual Studio Dark grey level -> Ayu Mirage color.
        // VS Dark uses 0x1f for panels/tool windows, 0x28 for headers, 0x2e for
        // menus/popups, 0x33-0x3d for hover states, 0x42 for borders, 0xd6-0xfa for text.
        ramp =
        [
            (0x00, Rgba.Parse("#101219")),
            (0x0a, Rgba.Parse("#171a22")),
            (0x14, Rgba.Parse("#1f222c")),
            (0x1a, Rgba.Parse("#2a2e3a")),
            (0x1c, Rgba.Parse("#2f3340")),
            (0x1f, p.Panel),                       // #353944
            (0x28, Rgba.Parse("#3a3e49")),
            (0x2e, Rgba.Parse("#3e424d")),
            (0x33, p.ElementHover),                // #43464f
            (0x3d, Rgba.Parse("#4b4e57")),
            (0x42, p.Border),                      // #53565d
            (0x4d, Rgba.Parse("#5b5e66")),
            (0x5c, Rgba.Parse("#686b71")),
            (0x70, p.TextPlaceholder),             // #7b7d7f
            (0x80, Rgba.Parse("#878889")),
            (0x99, p.TextMuted),                   // #9a9a98
            (0xb2, Rgba.Parse("#adaca7")),
            (0xc8, Rgba.Parse("#bbb9b2")),
            (0xd6, Rgba.Parse("#c3c1b9")),
            (0xf1, p.Text),                        // #cccac2
            (0xff, Rgba.Parse("#dbd9d1")),
        ];
    }

    /// <param name="carriesLightText">The color may be a fill behind light text (false for text colors).</param>
    public Rgba Map(Rgba c, bool carriesLightText)
    {
        if (c.A == 0)
        {
            return c;
        }

        var chroma = Math.Max(c.R, Math.Max(c.G, c.B)) - Math.Min(c.R, Math.Min(c.G, c.B));
        if (chroma <= 12)
        {
            return MapNeutral(c);
        }

        return MapChromatic(c, carriesLightText);
    }

    private Rgba MapNeutral(Rgba c)
    {
        var level = (c.R + c.G + c.B) / 3;

        // Translucent pure white/black are overlays (hover tints, shadows, dividers);
        // they read correctly on any dark background, so keep them.
        if (c.A < 0x80 && (level <= 8 || level >= 247))
        {
            return c;
        }

        // VS Dark paints editor-like surfaces with exactly #1e1e1e.
        if (c.R == 0x1e && c.G == 0x1e && c.B == 0x1e)
        {
            return p.EditorBackground.WithAlpha(c.A);
        }

        return Ramp(level).WithAlpha(c.A);
    }

    public Rgba Ramp(int level)
    {
        for (var i = 1; i < ramp.Length; i++)
        {
            if (level <= ramp[i].Level)
            {
                var (l0, c0) = ramp[i - 1];
                var (l1, c1) = ramp[i];
                return Rgba.Lerp(c0, c1, (level - l0) / (double)(l1 - l0));
            }
        }

        return ramp[^1].Color;
    }

    private Rgba MapChromatic(Rgba c, bool carriesLightText)
    {
        var (h, s, l) = ToHsl(c);
        var target = TargetForHue(h);
        var (th, ts, tl) = ToHsl(target);

        double ns, nl;
        if (l >= 0.5)
        {
            // Foreground-like accent: snap close to the Ayu accent, keep relative brightness.
            nl = Math.Clamp(tl + (l - 0.68) * 0.5, 0.45, 0.92);
            ns = ts * Math.Clamp(s / 0.6, 0.45, 1.0);
        }
        else
        {
            // Background-like (selection, banners, diff lines): keep darkness, take the hue.
            nl = l;
            ns = Math.Min(ts, 0.6) * Math.Clamp(s / 0.5, 0.35, 1.0);
        }

        var mapped = FromHsl(th, ns, nl);

        // Dark uses mid-tone accents (#7160e8, #007acc, #df2424, ...) as fills behind white text:
        // buttons, badges, selections. Ayu's accents are much lighter, so the hue mapping above
        // would leave light text on a light fill. Keep such fills dark enough for Ayu's text.
        if (carriesLightText && Contrast(c, White) >= FillCarriesTextContrast)
        {
            if (Contrast(mapped, LightestText) < TextOnFillContrast)
            {
                // Dark, muted fill like Ayu's own (#24556f), instead of a deep saturated one.
                ns = Math.Min(ns, 0.6);
                while (nl > 0.15 && Contrast(mapped, LightestText) < TextOnFillContrast)
                {
                    nl -= 0.01;
                    mapped = FromHsl(th, ns, nl);
                }
            }
        }

        return mapped.WithAlpha(c.A);
    }

    private const double FillCarriesTextContrast = 3.5;
    private const double TextOnFillContrast = 4.5;
    private static readonly Rgba White = new(0xff, 0xff, 0xff);
    private static readonly Rgba LightestText = Rgba.Parse("#dbd9d1");

    /// <summary>True when black text would read better on the color than white text.</summary>
    public static bool IsLight(Rgba c) => Contrast(c, Black) > Contrast(c, White);

    private static readonly Rgba Black = new(0, 0, 0);

    /// <summary>WCAG contrast ratio of two opaque colors (1 to 21).</summary>
    public static double Contrast(Rgba a, Rgba b)
    {
        static double Channel(byte v)
        {
            var c = v / 255.0;
            return c <= 0.03928 ? c / 12.92 : Math.Pow((c + 0.055) / 1.055, 2.4);
        }

        static double Luminance(Rgba c) => (0.2126 * Channel(c.R)) + (0.7152 * Channel(c.G)) + (0.0722 * Channel(c.B));

        var (la, lb) = (Luminance(a), Luminance(b));
        return (Math.Max(la, lb) + 0.05) / (Math.Min(la, lb) + 0.05);
    }

    private Rgba TargetForHue(double h) => h switch
    {
        < 15 or >= 345 => p.Red,
        < 38 => p.Orange,
        < 65 => p.Yellow,
        < 150 => p.Green,
        < 190 => p.Cyan,
        < 262 => p.Blue,      // includes VS 2026's lavender accent (#9184ee), which becomes Ayu's blue accent
        < 320 => p.Purple,
        _ => p.Red,
    };

    public static (double H, double S, double L) ToHsl(Rgba c)
    {
        double r = c.R / 255.0, g = c.G / 255.0, b = c.B / 255.0;
        var max = Math.Max(r, Math.Max(g, b));
        var min = Math.Min(r, Math.Min(g, b));
        var l = (max + min) / 2;
        if (max == min)
        {
            return (0, 0, l);
        }

        var d = max - min;
        var s = l > 0.5 ? d / (2 - max - min) : d / (max + min);
        double h;
        if (max == r)
        {
            h = ((g - b) / d) + (g < b ? 6 : 0);
        }
        else if (max == g)
        {
            h = ((b - r) / d) + 2;
        }
        else
        {
            h = ((r - g) / d) + 4;
        }

        return (h * 60, s, l);
    }

    public static Rgba FromHsl(double h, double s, double l)
    {
        double Hue(double p, double q, double t)
        {
            if (t < 0)
            {
                t += 1;
            }

            if (t > 1)
            {
                t -= 1;
            }

            return t switch
            {
                < 1.0 / 6 => p + ((q - p) * 6 * t),
                < 1.0 / 2 => q,
                < 2.0 / 3 => p + ((q - p) * ((2.0 / 3) - t) * 6),
                _ => p,
            };
        }

        double r, g, b;
        if (s == 0)
        {
            r = g = b = l;
        }
        else
        {
            var q = l < 0.5 ? l * (1 + s) : l + s - (l * s);
            var pp = (2 * l) - q;
            var hk = h / 360;
            r = Hue(pp, q, hk + (1.0 / 3));
            g = Hue(pp, q, hk);
            b = Hue(pp, q, hk - (1.0 / 3));
        }

        static byte B(double v) => (byte)Math.Round(Math.Clamp(v, 0, 1) * 255);
        return new Rgba(B(r), B(g), B(b));
    }
}
