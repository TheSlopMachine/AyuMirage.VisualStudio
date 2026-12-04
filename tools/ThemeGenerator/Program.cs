using System.Diagnostics;
using System.Text;
using AyuMirage.ThemeGenerator;

// Generates src/AyuMirage.Theme/AyuMirage.pkgdef from:
//   * Visual Studio 2026's own Dark theme (every pkgdef in the installation that
//     contributes colors to Themes\{1ded0138-...}), used as the complete list of UI colors;
//   * Zed's Ayu Mirage palette (palette/zed-ayu.json).
//
// Usage: AyuMirage.ThemeGenerator [--vs <VS install path>] [--repo <repo root>]

const string ThemeName = "Ayu Mirage";
var themeId = new Guid("244e17f8-fd8b-4da4-b6a1-438bf9f8c25e");
var darkThemeId = new Guid("1ded0138-47ce-435e-84ef-9ec1f439b749");

var vsPath = GetArg("--vs") ?? FindVisualStudio();
var repoRoot = GetArg("--repo") ?? FindRepoRoot();
var idePath = Path.Combine(vsPath, "Common7", "IDE");
var outputPath = Path.Combine(repoRoot, "src", "AyuMirage.Theme", "AyuMirage.pkgdef");

Console.WriteLine($"Visual Studio: {vsPath}");

// 1. Read every Dark theme blob and prove the codec round-trips it byte for byte.
var blobs = Directory.EnumerateFiles(idePath, "*.pkgdef", SearchOption.AllDirectories)
    .Order(StringComparer.OrdinalIgnoreCase)
    .SelectMany(f => Pkgdef.ReadThemeBlobs(f, darkThemeId))
    .ToList();
if (blobs.Count == 0)
{
    Fail($"No Dark theme colors found under {idePath}.");
}

var keys = new Dictionary<string, ThemeKey>(StringComparer.Ordinal);
var keyOrder = new List<string>();
foreach (var blob in blobs)
{
    var categories = ThemeBlob.Read(blob.Data);
    if (!ThemeBlob.Write(categories).AsSpan().SequenceEqual(blob.Data))
    {
        Fail($"Round-trip mismatch for {blob.KeyName} in {blob.File}.");
    }

    if (!keys.TryGetValue(blob.KeyName, out var key))
    {
        keys[blob.KeyName] = key = new ThemeKey(blob.KeyName, []);
        keyOrder.Add(blob.KeyName);
    }

    // The same key can come from several files (e.g. VsGraphics); merge by category and color name.
    foreach (var category in categories)
    {
        var target = key.Categories.FirstOrDefault(c => c.Id == category.Id);
        if (target is null)
        {
            key.Categories.Add(new ColorCategory(category.Id, [.. category.Colors]));
            continue;
        }

        foreach (var color in category.Colors)
        {
            var i = target.Colors.FindIndex(c => c.Name == color.Name);
            if (i < 0)
            {
                target.Colors.Add(color);
            }
            else
            {
                target.Colors[i] = color;
            }
        }
    }
}

var sourceColorCount = keys.Values.Sum(k => k.Categories.Sum(c => c.Colors.Count));
Console.WriteLine($"Dark theme: {blobs.Count} blobs, {keys.Count} keys, {sourceColorCount} colors (codec round-trip OK).");

// 2. Map every color.
var palette = Palette.Load(Path.Combine(repoRoot, "palette", "zed-ayu.json"));
var mapper = new ColorMapper(palette);
var overrides = new Overrides(palette);
var usedOverrides = new HashSet<string>(StringComparer.Ordinal);

foreach (var (keyName, names) in overrides.Additions)
{
    if (!keys.TryGetValue(keyName, out var key))
    {
        Fail($"Cannot add colors to missing key '{keyName}'.");
    }

    var category = key.Categories[0];
    foreach (var name in names.Where(n => category.Colors.All(c => c.Name != n)))
    {
        category.Colors.Add(new ColorEntry(name, null, null));
    }
}

var output = new List<ThemeKey>();
foreach (var keyName in keyOrder.Where(k => !Overrides.SkippedKeys.Contains(k)))
{
    var source = keys[keyName];
    var mapped = new ThemeKey(keyName, []);
    foreach (var category in source.Categories)
    {
        var colors = new List<ColorEntry>(category.Colors.Count);
        foreach (var color in category.Colors)
        {
            var id = keyName + "/" + color.Name;
            if (Overrides.KeepUnchanged.Contains(id))
            {
                colors.Add(color);
                continue;
            }

            // A background keeps room for light text unless Dark pairs it with dark text.
            var textIsLight = color.Foreground is not { IsRaw: true } fg || ColorMapper.IsLight(fg.Rgba);
            var background = MapSide(color.Background, textIsLight);
            var foreground = MapSide(color.Foreground, carriesLightText: false);
            if (overrides.TryGet(keyName, color.Name, out var o))
            {
                usedOverrides.Add(id);
                if (o.Background is { } b)
                {
                    background = ColorValue.FromRgba(b);
                }

                if (o.Foreground is { } f)
                {
                    foreground = ColorValue.FromRgba(f);
                }
            }

            colors.Add(color with { Background = background, Foreground = foreground });
        }

        mapped.Categories.Add(new ColorCategory(category.Id, colors));
    }

    output.Add(mapped);
}

var unused = overrides.RequiredIds.Except(usedOverrides).ToList();
if (unused.Count > 0)
{
    Fail("Overrides that match no Visual Studio color (typo?):\n  " + string.Join("\n  ", unused));
}

// Shell and ShellInternal (the VS 2026 Fluent tokens) go last, like the built-in themes.
output = [.. output.OrderBy(k => k.Name is "Shell" or "ShellInternal" ? 1 : 0)];

// 3. Write the pkgdef (registration + color data).
var sb = new StringBuilder();
sb.Append("// Ayu Mirage for Visual Studio 2026.\r\n");
sb.Append("// GENERATED by tools/ThemeGenerator from Visual Studio's Dark theme and Zed's Ayu Mirage palette.\r\n");
sb.Append("// Do not edit by hand: change tools/ThemeGenerator and run build.ps1 -Regenerate.\r\n\r\n");
sb.Append($"[$RootKey$\\Themes\\{themeId:B}]\r\n");
sb.Append($"@=\"{ThemeName}\"\r\n");
sb.Append($"\"Name\"=\"{ThemeName}\"\r\n");
sb.Append($"\"FallbackId\"=\"{darkThemeId:B}\"\r\n\r\n");
foreach (var key in output)
{
    var data = ThemeBlob.Write(key.Categories);
    if (!ThemeBlob.Write(ThemeBlob.Read(data)).AsSpan().SequenceEqual(data))
    {
        Fail($"Output round-trip failed for {key.Name}.");
    }

    sb.Append(Pkgdef.FormatSection(themeId, key.Name, data));
    sb.Append("\r\n");
}

Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
File.WriteAllText(outputPath, sb.ToString(), new UTF8Encoding(false));

var outputColorCount = output.Sum(k => k.Categories.Sum(c => c.Colors.Count));
Console.WriteLine($"Wrote {outputPath}");
Console.WriteLine($"  {output.Count} keys, {outputColorCount} colors, {usedOverrides.Count} explicit overrides.");
return 0;

ColorValue? MapSide(ColorValue? value, bool carriesLightText) =>
    value is { IsRaw: true } v ? ColorValue.FromRgba(mapper.Map(v.Rgba, carriesLightText)) : value;

string? GetArg(string name)
{
    var i = Array.IndexOf(args, name);
    return i >= 0 && i + 1 < args.Length ? args[i + 1] : null;
}

static string FindVisualStudio()
{
    var vswhere = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFilesX86), "Microsoft Visual Studio", "Installer", "vswhere.exe");
    var psi = new ProcessStartInfo(vswhere, "-latest -prerelease -products * -version [18.0,19.0) -property installationPath")
    {
        RedirectStandardOutput = true,
        UseShellExecute = false,
    };
    using var process = Process.Start(psi) ?? throw new InvalidOperationException("Cannot start vswhere.");
    var path = process.StandardOutput.ReadToEnd().Trim().Split('\n').FirstOrDefault()?.Trim();
    process.WaitForExit();
    return string.IsNullOrEmpty(path) ? throw new InvalidOperationException("Visual Studio 2026 not found; pass --vs.") : path;
}

static string FindRepoRoot()
{
    for (var dir = new DirectoryInfo(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
    {
        if (File.Exists(Path.Combine(dir.FullName, "AyuMirage.VisualStudio.slnx")))
        {
            return dir.FullName;
        }
    }

    throw new InvalidOperationException("Repository root not found; pass --repo.");
}

[System.Diagnostics.CodeAnalysis.DoesNotReturn]
static void Fail(string message)
{
    Console.Error.WriteLine("error: " + message);
    Environment.Exit(1);
}
