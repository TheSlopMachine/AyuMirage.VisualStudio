using System;
using System.Collections.Generic;

namespace AyuMirage.Theme;

/// <summary>Identifiers shared by the package, the command table and Visual Studio's Theme menu.</summary>
internal static class ThemeIds
{
    /// <summary>The themes registered by AyuMirage.pkgdef.</summary>
    public static readonly Guid AyuMirage = new("244e17f8-fd8b-4da4-b6a1-438bf9f8c25e");

    /// <summary>Ayu Mirage with Visual Studio 2017-style reduced syntax colors.</summary>
    public static readonly Guid AyuMirageReduced = new("0239ad37-bc78-495a-95aa-9801791fcf25");

    /// <summary>This extension's themes and the commands that put them into the Theme menu.</summary>
    public static readonly (Guid ThemeId, int CommandId)[] OwnThemes =
    [
        (AyuMirage, ApplyAyuMirageCommand),
        (AyuMirageReduced, ApplyAyuMirageReducedCommand),

        // Syntax schemes from palette/syntax-schemes.json; commands 0x0102 and up.
        (new("ded04b81-dfa1-4f63-906d-37f962e70526"), 0x0102), // Ayu Mirage Nordic Ash
        (new("9eb761de-90d4-491f-993b-c232ae30fd86"), 0x0103), // Ayu Mirage Glacier & Sage
        (new("cafe9f7b-148a-4818-9fae-9518f77d541b"), 0x0104), // Ayu Mirage Warm Obsidian
        (new("77d6b97e-8d35-49fe-9346-21212d8b5d0b"), 0x0105), // Ayu Mirage Amethyst Ink
        (new("b9304881-559d-45eb-9246-dad203ee4f9e"), 0x0106), // Ayu Mirage Alabaster Night
        (new("fc5467ae-8c69-4ae8-a3c2-935a386e7042"), 0x0107), // Ayu Mirage Phosphor Stealth
    ];

    public static readonly Guid HighContrast = new("a5c004b4-2d4b-494e-bf01-45fc492522c7");

    /// <summary>
    /// Themes that Visual Studio's WindowManagement package shows as static, iconed commands
    /// (Light, Dark and the eleven tinted themes). Every other user-visible theme goes into the
    /// dynamic, text-only part of the Theme menu.
    /// </summary>
    public static readonly HashSet<Guid> StaticMenuThemes = new()
    {
        new("de3dbbcd-f642-433c-8353-8f1df4370aba"), // Light
        new("1ded0138-47ce-435e-84ef-9ec1f439b749"), // Dark
        new("dcf54a0c-0a13-4c3e-b9d9-cd49a3b40db7"), // Bubblegum
        new("2efd7986-7725-488f-9029-897675d530c1"), // Cool Breeze
        new("d05a431f-05cd-4217-aaf0-e34bed9ef215"), // Cool Slate
        new("470cc756-c742-4f74-bbda-eb3945781cca"), // Icy Mint
        new("0c0b67f0-0f88-4926-b7ed-c5b7ce297d39"), // Juicy Plum
        new("899b03b0-4f44-451b-83d3-c0a45a867ea6"), // Mango Paradise
        new("55b5c952-62c2-44f3-84af-1ffd64671e7d"), // Moonlight Glow
        new("ab9d63ee-e782-447d-9d20-2f8dbac77843"), // Mystical Forest
        new("f9d3117a-f2f6-48fb-8132-62dc0ee556b6"), // Silky Pink
        new("6db719f2-768e-49e5-a4c5-b177b058368d"), // Spicy Red
        new("e39bddaf-0bdc-4a8c-901d-b7a7ade66e37"), // Sunny Day
    };

    /// <summary>Command set of the built-in Theme menu (Tools &gt; Theme).</summary>
    public static readonly Guid ThemeSwitcherCommands = new("0259551c-2230-470d-aa14-4bcc728ee25d");

    /// <summary>First command id of the dynamic custom-theme list in <see cref="ThemeSwitcherCommands"/>.</summary>
    public const uint FirstCustomThemeCommand = 0x100;

    public const string PackageGuidString = "055884b6-686a-49ae-8cad-1bf9fefa3f65";

    public static readonly Guid CommandSet = new("2dbf9bea-accc-4797-98ae-e1b7d0385112");

    public const int ApplyAyuMirageCommand = 0x0100;

    public const int ApplyAyuMirageReducedCommand = 0x0101;
}
