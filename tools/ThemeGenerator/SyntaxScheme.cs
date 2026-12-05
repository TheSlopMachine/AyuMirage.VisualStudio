using System.Text.Json;

namespace AyuMirage.ThemeGenerator;

/// <summary>
/// An alternative set of syntax colors for the Ayu Mirage UI (palette/syntax-schemes.json).
/// See the file's $comment for how each role maps to Visual Studio's classifications.
/// </summary>
internal sealed record SyntaxScheme(
    Guid Id,
    string Name,
    Rgba Logic,
    Rgba Declarations,
    Rgba Types,
    Rgba Keywords,
    Rgba Conditionals,
    Rgba Constants,
    Rgba Strings,
    Rgba Punctuation,
    Rgba CommentsText,
    Rgba CommentsDocTags,
    Rgba CommentsDocAttributes)
{
    public static List<SyntaxScheme> Load(string path)
    {
        using var doc = JsonDocument.Parse(File.ReadAllText(path));
        var schemes = new List<SyntaxScheme>();
        foreach (var s in doc.RootElement.GetProperty("schemes").EnumerateArray())
        {
            var colors = s.GetProperty("colors");
            Rgba Color(string role) => Rgba.Parse(colors.GetProperty(role).GetString()!);
            schemes.Add(new SyntaxScheme(
                Guid.Parse(s.GetProperty("id").GetString()!),
                s.GetProperty("name").GetString()!,
                Color("logic"),
                Color("declarations"),
                Color("types"),
                Color("keywords"),
                Color("conditionals"),
                Color("constants"),
                Color("strings"),
                Color("punctuation"),
                Color("commentsText"),
                Color("commentsDocTags"),
                Color("commentsDocAttributes")));
        }

        return schemes;
    }
}
