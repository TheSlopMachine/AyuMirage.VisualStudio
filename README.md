# Ayu Mirage for Visual Studio 2026

Zed's Ayu Mirage theme for Visual Studio 2026 (18.x). It recolors every color Visual Studio's Dark
theme defines (window chrome, menus, tool windows, dialogs, designers and so on) and syntax highlighting,
and it shows up in **Tools > Theme** with its own color swatch next to the built-in themes.

It comes in eight variants with the same UI colors and different syntax colors:

- **Ayu Mirage**: Zed's full syntax highlighting.
- **Ayu Mirage Reduced**: fewer syntax colors, in the spirit of Visual Studio 2017's Light theme.
  Only keywords, types, strings, comments and preprocessor code are colored; everything else
  (methods, variables, parameters, members, numbers, operators) is plain text.
- **Ayu Mirage Nordic Ash, Glacier & Sage, Warm Obsidian, Amethyst Ink, Alabaster Night,
  Phosphor Stealth**: muted schemes where plain code is bright, keywords and punctuation recede,
  and one accent marks methods. See [Syntax schemes](#syntax-schemes).

## Install

1. Close Visual Studio.
2. Install the VSIX: double-click `artifacts/AyuMirage.vsix`, or build and install in one go:

   ```powershell
   ./build.ps1 -Install
   ```

3. Start Visual Studio and pick one of the **Ayu Mirage** themes in **Tools > Theme**.

Requirements for building: Visual Studio 2026 with the *Visual Studio extension development*
workload, and the .NET 10 SDK if you regenerate the theme.

### Fonts (optional)

Zed uses Lilex for code and IBM Plex Sans for its UI. To get the same look:

```powershell
./scripts/Set-AyuMirageFonts.ps1 -ImportSettings
```

The script downloads both fonts from their official GitHub releases (SIL Open Font License),
installs them for the current user only (no administrator rights), then starts Visual Studio and
imports `settings/AyuMirage.Fonts.vssettings`. That file only sets font faces and sizes: Lilex
11 pt in the editor, Lilex 10 pt in Output, Find Results, the Command and Immediate windows and
the Terminal, and IBM Plex Sans 9 pt for the environment. Without `-ImportSettings` it only installs
the fonts; you can import the file later via **Tools > Import and Export Settings**.

To go back, set the fonts to *Automatic* or *Cascadia Mono* in **Tools > Options > Environment >
Fonts and Colors**.

### Uninstall

Switch to a theme other than Ayu Mirage first, then remove *Ayu Mirage Theme* in **Extensions > Manage
Extensions**. If you uninstall while one of its themes is active, Visual Studio falls back to Dark on
the next start.

## How the theme is made

Visual Studio 2026 Dark is spread over 27 pkgdef files and roughly 3,000 named colors.
Instead of copying a handful of them by hand, `tools/ThemeGenerator` builds the theme from the
installed Dark theme:

1. It reads every Dark color blob from the pkgdefs under `Common7\IDE` and checks that it can
   write each one back byte for byte.
2. It maps each color onto the Ayu Mirage palette (`palette/zed-ayu.json`, Zed's file, unchanged):
   - greys go through a ramp from Visual Studio's grey levels to Ayu's surfaces and text;
   - accent colors move to the nearest Ayu hue, keeping their relative lightness;
   - accent fills that carry white text in Dark (buttons, badges, the selection in property
     grids) are kept dark enough for Ayu's light text, at least 4.5:1;
   - translucent overlays and fully transparent colors stay as they are.
3. About 380 explicit overrides then set what a ramp cannot get right: syntax colors, editor
   selection and highlights, the status bar, tabs, Fluent accent tokens and so on. The generator
   fails if an override names a color that does not exist, so typos and colors removed by a
   Visual Studio update show up at once.
4. It writes `src/AyuMirage.Theme/AyuMirage.pkgdef`: the registration of every variant (falling back
   to Dark for anything Visual Studio adds later) and its color data. All variants run the same
   steps; only the syntax overrides differ (`reduced` and `scheme` in `Overrides.cs`).

Regenerate after changing the generator or after a Visual Studio update:

```powershell
./build.ps1 -Regenerate
```

### Syntax colors

| Element | Ayu Mirage | Ayu Mirage Reduced |
| --- | --- | --- |
| Keywords, preprocessor | `#ffad65` | `#ffad65` |
| Types (classes, structs, interfaces) | `#73cfff` | `#73cfff` |
| Enum types | `#fead66` | `#73cfff` |
| Properties, fields, events | `#72cffe` | plain |
| Methods, functions | `#ffd173` | plain |
| Strings | `#d4fe7f` | `#d4fe7f` |
| Escape sequences | `#9b9b99` | as strings |
| Regex | `#95e6cb` | as strings |
| Numbers, constants, parameters | `#dfbfff` | plain |
| Enum members | `#fead66` | plain |
| Operators | `#f29e74` | plain |
| Comments / doc comments | `#5c6773` / `#9b9b99` | `#5c6773` / `#9b9b99` |
| Variables, namespaces, plain text | `#cccac2` | `#cccac2` |

Markup (XAML, HTML, XML, CSS), rainbow braces and the terminal look the same in both variants.

### Syntax schemes

The other six variants come from `palette/syntax-schemes.json`. Each scheme has twelve roles;
Visual Studio's classifications decide how closely they can be followed:

| Role | Colors in Visual Studio |
| --- | --- |
| logic | Plain code: variables, parameters, fields, properties, events, namespaces, enum members |
| declarations | Methods and functions, declared or called (Visual Studio classifies both as "method name") |
| types | Classes, structs, interfaces, enums, delegates, records, type parameters |
| keywords | Keywords, including `null`, `true` and `false`, and preprocessor directives |
| conditionals | Control keywords: `if`, `else`, `switch`, `for`, `return`, `throw`, `break`, ... |
| flowExits | Not used: Visual Studio has one classification for all control keywords |
| constants | Numbers and named constants |
| strings | Strings, escape sequences, regex |
| punctuation | Punctuation and operators |
| commentsText | Comments (`//` included: it is one classification) and doc comment text |
| commentsDocTags | Doc comment delimiters (`///`, `<`, `>`), tag and attribute names |
| commentsDocAttributes | Doc comment attribute values |

To add or change a scheme, edit the file (new schemes need a fresh `id`), add its command to
`ThemeIds.cs`, `AyuMirage.Theme.vsct` and the image manifest, and run `./build.ps1 -Regenerate`.

This follows Zed with one deliberate change: Zed paints markup tags and attribute names the same
blue, which makes XAML and HTML hard to scan, so attribute names use the function yellow.

### Theme menu entry

Visual Studio gives extension themes a text-only entry at the bottom of **Tools > Theme**; only
the built-in themes get a color swatch. To match them, the VSIX contains a small package
(`AyuMirageThemePackage`) that:

- adds a command with a swatch for each variant (`Resources/*Swatch.xaml`) to the theme list,
  right after the built-in themes. Ayu Mirage's swatch is its accent frame around the editor
  background; Reduced adds a corner mark in the text color, and the schemes use their
  declarations color for the frame and their string color for the corner;
- hides the duplicate text-only entries with a priority command target that serves the rest of the
  custom-theme list in the same order Visual Studio uses, so other installed themes stay listed
  and keep working.

The package loads in the background when Visual Studio starts. The themes themselves live in
`AyuMirage.pkgdef` and work without it.

The list of built-in themes the menu shows with swatches is hard-coded in `ThemeIds.cs`
(`StaticMenuThemes`). If a Visual Studio update adds a built-in theme, add its GUID there, or that
theme will also appear as a plain text entry.

## Repository layout

```
build.ps1                      Build, validate and optionally install the VSIX
palette/                       Zed's Ayu theme file (source of all colors) and its license;
                               syntax-schemes.json for the scheme variants
scripts/Set-AyuMirageFonts.ps1 Optional font installer and settings import
settings/                      Font settings (.vssettings)
src/AyuMirage.Theme/           The VSIX: generated pkgdef, menu package, command table, images
tools/ThemeGenerator/          Generator that builds AyuMirage.pkgdef from the installed Dark theme
```

## Development

- `./build.ps1` builds `artifacts/AyuMirage.vsix` and checks its contents.
- `./build.ps1 -Install -Experimental` installs into the experimental instance, which you can try
  without closing your main Visual Studio: `devenv /rootsuffix Exp`.
- Pressing F5 on `AyuMirage.Theme` in Visual Studio deploys to the experimental instance and
  starts it.

## License

MIT, see [LICENSE](LICENSE). The Ayu palette is MIT-licensed by Ike Ku; the fonts are not
bundled. See [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
