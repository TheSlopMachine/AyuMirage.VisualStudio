namespace AyuMirage.ThemeGenerator;

/// <summary>An explicit color for one entry. Null sides keep the generically mapped value.</summary>
internal sealed record Override(Rgba? Background, Rgba? Foreground);

/// <summary>
/// Role-specific colors that the generic mapping cannot infer: editor surfaces, syntax
/// highlighting, selection, diagnostics, window chrome and status colors.
/// Keys are the registry key names Visual Studio Dark uses (e.g. "Text Editor MEF Items").
/// </summary>
internal sealed class Overrides
{
    /// <summary>Theme keys left to the Dark fallback: named swatch palettes users pick from, not UI roles.</summary>
    public static readonly HashSet<string> SkippedKeys = new(StringComparer.Ordinal) { "Decorative", "DecorativeMPF" };

    /// <summary>Colors copied unchanged (system conventions such as the red close button).</summary>
    public static readonly HashSet<string> KeepUnchanged = new(StringComparer.Ordinal)
    {
        "ShellInternal/CaptionControlCloseFillPrimary",
        "ShellInternal/CaptionControlCloseFillSecondary",
        "ShellInternal/CaptionControlCloseTextFillPrimary",
        "ShellInternal/CaptionControlCloseTextFillSecondary",
    };

    private readonly Dictionary<string, Override> map = new(StringComparer.Ordinal);

    /// <summary>Entries not present in VS Dark that the theme adds (key -> names), e.g. Roslyn field/property classifications.</summary>
    public Dictionary<string, List<string>> Additions { get; } = new(StringComparer.Ordinal);

    public Overrides(Palette p, bool reduced = false, SyntaxScheme? scheme = null)
    {
        var editorBg = p.EditorBackground;
        var text = p.Text;
        var blue = p.Accent;

        // Derived editor colors (Zed alpha colors composited over the editor background).
        var selection = blue.WithAlpha(0x3d).Over(editorBg);                // Zed players[0].selection
        var inactiveSelection = blue.WithAlpha(0x1f).Over(editorBg);
        var activeLine = p.Style("editor.active_line.background").Over(editorBg);
        var readHighlight = p.Style("editor.document_highlight.read_background").Over(editorBg);
        var writeHighlight = p.Style("editor.document_highlight.write_background").Over(editorBg);
        var findMatch = p.Style("search.match_background").Over(editorBg);
        var braceMatch = blue.WithAlpha(0x2e).Over(editorBg);
        var wrapGuide = p.Style("editor.active_wrap_guide").Over(editorBg);
        var indentGuide = text.WithAlpha(0x14).Over(editorBg);
        var invisible = p.Style("editor.line_number");
        var popup = Rgba.Parse("#3e424d");
        var lineNumber = p.Style("editor.line_number");
        var activeLineNumber = p.Style("editor.active_line_number");
        var hintBg = activeLine;

        // Syntax (Zed "syntax" block).
        var keyword = p.Syntax("keyword");
        var comment = p.Syntax("comment");
        var docComment = p.Syntax("comment.doc");
        var str = p.Syntax("string");
        var escape = p.Syntax("string.escape");
        var regex = p.Syntax("string.regex");
        var special = p.Syntax("string.special");
        var number = p.Syntax("number");
        var constant = p.Syntax("constant");
        var op = p.Syntax("operator");
        var punctuation = p.Syntax("punctuation");
        var type = p.Syntax("type");
        var enumType = p.Syntax("enum");
        var function = p.Syntax("function");
        var property = p.Syntax("property");
        var variable = p.Syntax("variable");
        var parameter = p.Syntax("variable.parameter");
        var ns = p.Syntax("namespace");
        var preproc = p.Syntax("preproc");
        var tag = p.Syntax("tag");
        var attribute = p.Syntax("attribute");
        var selector = p.Syntax("selector");
        var label = p.Syntax("label");
        var variant = p.Syntax("variant");
        var hint = p.Syntax("hint");
        var linkUri = p.Syntax("link_uri");

        // Markup attribute names: Zed paints tags and attributes the same blue, which makes
        // XAML/HTML hard to scan. Use Ayu's function yellow for attribute names instead.
        var markupAttribute = function;
        var excluded = p.TextPlaceholder;

        // Colors that keep their full value in the reduced variant: markup (XAML, HTML, XML, CSS),
        // rainbow braces and the terminal are not code syntax.
        var markupProperty = property;
        var markupPunctuation = punctuation;
        var markupOperator = op;
        var (braceOne, braceTwo) = (function, constant);
        var ansiWhite = punctuation;

        // Code roles Zed does not separate; the variants below can give them their own colors.
        var codeText = text;                 // plain code: identifiers, literals Visual Studio leaves uncolored
        var control = keyword;               // if, for, return, throw, ...
        var docTag = comment;                // doc comment delimiters (///, <, >) and tag names
        var docAttributeName = docComment;
        var docAttributeValue = docComment;
        var regexClass = blue;
        var regexOperator = op;

        if (reduced)
        {
            // Visual Studio 2017 style: only keywords, types, strings, comments, preprocessor and
            // excluded code are colored; identifiers, members, numbers and operators are plain text.
            function = property = variable = parameter = ns = label = variant = constant = codeText;
            op = punctuation = number = attribute = codeText;
            escape = regex = regexClass = regexOperator = str;
            enumType = type;
        }
        else if (scheme is not null)
        {
            codeText = variable = parameter = property = ns = label = variant = scheme.Logic;
            function = scheme.Declarations;
            type = enumType = scheme.Types;
            keyword = preproc = attribute = scheme.Keywords;
            control = scheme.Conditionals;
            number = constant = scheme.Constants;
            str = escape = regex = regexClass = regexOperator = scheme.Strings;
            op = punctuation = scheme.Punctuation;
            comment = docComment = scheme.CommentsText;
            docTag = docAttributeName = scheme.CommentsDocTags;
            docAttributeValue = scheme.CommentsDocAttributes;
        }

        // ---------------- Window chrome (VS 2026 Fluent tokens) ----------------
        Bg("ShellInternal", "EnvironmentBackground", p.TitleBar);
        Bg("ShellInternal", "EnvironmentBody", p.TitleBar);
        Bg("ShellInternal", "EnvironmentBodyText", text);
        Bg("ShellInternal", "EnvironmentBorder", blue);
        Bg("ShellInternal", "EnvironmentBorderInactive", p.Border);
        Bg("ShellInternal", "EnvironmentHeader", p.Panel);
        Bg("ShellInternal", "EnvironmentHeaderInactive", p.Panel);
        Bg("ShellInternal", "EnvironmentTab", p.Panel);
        Bg("ShellInternal", "EnvironmentTabInactive", p.Panel);
        Bg("ShellInternal", "EnvironmentLogo", blue);
        Bg("ShellInternal", "EnvironmentIndicator", blue.WithAlpha(0x66));
        Bg("ShellInternal", "StatusBarBackgroundFillRest", new Rgba(0, 0, 0, 0));
        Bg("ShellInternal", "StatusBarBackgroundFillBuilding", p.BorderFocused);
        Bg("ShellInternal", "StatusBarBackgroundFillSolutionLoading", p.InfoBackground);
        Bg("ShellInternal", "StatusBarBackgroundFillDebugging", Rgba.Parse("#7a4418"));

        Bg("Shell", "AccentFillDefault", blue);
        Bg("Shell", "AccentFillSecondary", blue.WithAlpha(0xe5));
        Bg("Shell", "AccentFillTertiary", blue.WithAlpha(0xcc));
        Bg("Shell", "AccentFillSenary", blue.WithAlpha(0x1f));
        Bg("Shell", "AccentFillAlt", Rgba.Parse("#a6e1ff"));
        Bg("Shell", "AccentTextFillPrimary", blue);
        Bg("Shell", "AccentTextFillSecondary", blue);
        Bg("Shell", "AccentTextFillTertiary", Rgba.Parse("#5bb8e6"));
        Bg("Shell", "AccentFillSelectedTextBackground", p.BorderFocused);
        Bg("Shell", "AccentFillSelectedTextBackgroundSubtle", blue.WithAlpha(0x40));
        Bg("Shell", "TextOnAccentFillPrimary", Rgba.Parse("#1f2430"));
        Bg("Shell", "TextOnAccentFillSecondary", Rgba.Parse("#1f2430").WithAlpha(0x99));
        Bg("Shell", "TextOnAccentFillSelectedText", text);
        Bg("Shell", "TextFillPrimary", text);
        Bg("Shell", "TextFillSecondary", text.WithAlpha(0xc8));
        Bg("Shell", "TextFillTertiary", text.WithAlpha(0x8b));
        Bg("Shell", "SolidBackgroundFillBase", p.Panel);
        Bg("Shell", "SolidBackgroundFillSecondary", p.TitleBar);
        Bg("Shell", "SolidBackgroundFillTertiary", p.Panel);
        Bg("Shell", "SolidBackgroundFillQuaternary", p.ElementHover);
        Bg("Shell", "SolidBackgroundFillQuinary", p.Border);
        Bg("Shell", "SolidBackgroundFillSenary", Rgba.Parse("#5b5e66"));
        Bg("Shell", "SurfaceBackgroundFillDefault", popup);
        Bg("Shell", "SystemFillAttention", blue);
        Bg("Shell", "SystemFillCaution", p.Warning);
        Bg("Shell", "SystemFillCautionBackground", p.WarningBackground);
        Bg("Shell", "SystemFillCritical", p.Error);
        Bg("Shell", "SystemFillCriticalBackground", p.ErrorBackground);
        Bg("Shell", "SystemFillSuccess", p.Success);
        Bg("Shell", "SystemFillSuccessBackground", p.SuccessBackground);
        Bg("Shell", "HyperlinkFillPrimary", blue);
        Bg("Shell", "HyperlinkFillSecondary", blue);
        Bg("Shell", "HyperlinkFillTertiary", blue.WithAlpha(0xe6));
        Bg("Shell", "FocusStrokeOuter", blue);

        // ---------------- Editor popups (QuickInfo, completion) ----------------
        Bg("EditorOverride", "PopupBackground", popup);
        Bg("EditorOverride", "PopupBorder", p.Border);
        Bg("EditorOverride", "PopupHyperlink", blue);
        Bg("EditorOverride", "PopupSelectedBackground", p.ElementActive);
        Bg("EditorOverride", "PopupSelectedText", text);
        Bg("EditorOverride", "PopupSubtleText", p.TextMuted);
        Bg("EditorOverride", "PopupText", text);

        // ---------------- Text editor: surfaces ----------------
        const string TM = "Text Editor Text Manager Items";
        Set(TM, "Plain Text", editorBg, codeText);
        Bg(TM, "Selected Text", selection);
        Bg(TM, "Inactive Selected Text", inactiveSelection);
        Bg(TM, "Indicator Margin", editorBg);
        Set(TM, "Visible Whitespace", null, invisible);
        Set(TM, "outlining.chevron.expanded", editorBg, p.TextPlaceholder);
        Set(TM, "outlining.chevron.collapsed", editorBg, p.TextPlaceholder);

        const string MEF = "Text Editor MEF Items";
        Bg(MEF, "Selected Text", selection);
        Bg(MEF, "Inactive Selected Text", inactiveSelection);
        Bg(MEF, "Matched Selected Text", readHighlight);
        Set(MEF, "CurrentLineActiveFormat", activeLine, activeLine);
        Fg(MEF, "Line Number", lineNumber);
        Fg(MEF, "Selected Line Number", activeLineNumber);
        Set(MEF, "Visible Whitespace", null, invisible);
        Fg(MEF, "Word Wrap Glyph", invisible);
        Bg(MEF, "Suggestion Margin", editorBg);
        Set(MEF, "outlining.chevron.expanded", editorBg, p.TextPlaceholder);
        Set(MEF, "outlining.chevron.collapsed", editorBg, p.TextPlaceholder);
        Set(MEF, "outlining.collapsehintadornment", activeLine, text);
        Fg(MEF, "outlining.verticalrule", p.BorderVariant);
        Fg(MEF, "MaxLineLengthGuide", wrapGuide);
        Bg(MEF, "Block Structure Adornments", indentGuide);
        Set(MEF, "MarkerFormatDefinition/HighlightedReference", readHighlight, readHighlight);
        Set(MEF, "MarkerFormatDefinition/HighlightedWrittenReference", writeHighlight, writeHighlight);
        Set(MEF, "MarkerFormatDefinition/HighlightedDefinition", writeHighlight, writeHighlight);
        Set(MEF, "MarkerFormatDefinition/FindHighlight", findMatch, findMatch);
        Bg(MEF, "MarkerFormatDefinition/ScopeHighlight", activeLine);
        Bg(MEF, "brace matching", braceMatch);
        Bg(MEF, "Peek Background", Rgba.Parse("#1f2330"));
        Bg(MEF, "Peek Background Unfocused", Rgba.Parse("#2a2e3a"));
        Fg(MEF, "Peek Focused Border", blue);
        Fg(MEF, "Peek Label Text", text);
        Bg(MEF, "Peek Highlighted Text", findMatch);
        Bg(MEF, "Peek Highlighted Text Unfocused", p.ElementHover);
        Bg(MEF, "StickyScroll Background", Rgba.Parse("#2a2e3a"));
        Fg(MEF, "LightBulb Action Display Text Suffix", p.TextMuted);
        Bg(MEF, "Razor Code", Rgba.Parse("#2a2e3a"));
        Set(MEF, "HTML Server-Side Script", p.WarningBackground, p.Warning);
        Set(MEF, "Current Statement", p.Yellow, editorBg);
        Set(MEF, "Current Statement (new context)", p.Orange, editorBg);
        Set(MEF, "Current Statement (historical mode)", p.Green, editorBg);
        Set(MEF, "Call Return", p.Cyan, editorBg);
        Set(MEF, "Call Return (historical mode)", p.Green, editorBg);
        Set(MEF, "Expression Hover Highlight", p.Yellow, editorBg);

        // Diff / changes (Zed created/modified/deleted).
        Bg(MEF, "deltadiff.add.line", p.SuccessBackground.WithAlpha(0x80).Over(editorBg));
        Set(MEF, "deltadiff.add.word", p.SuccessBackground, p.Success);
        Bg(MEF, "deltadiff.remove.line", p.ErrorBackground.WithAlpha(0xb0).Over(editorBg));
        Set(MEF, "deltadiff.remove.word", Rgba.Parse("#662e2d"), p.Error);
        Bg(MEF, "Track Changes before save", p.Style("modified"));
        Bg(MEF, "Track Changes after save", p.Style("created"));
        Bg(MEF, "Track reverted changes", p.Style("renamed"));

        // Diagnostics.
        Fg(MEF, "syntax error", p.Error);
        Fg(MEF, "compiler error", p.Cyan);
        Fg(MEF, "other error", p.Purple);
        Fg(MEF, "compiler warning", p.Warning);
        Fg(MEF, "information", p.Info);
        Fg(MEF, "hinted suggestion", p.TextPlaceholder);
        Fg(MEF, "mismatched brace", p.Error);
        Fg(MEF, "brace pair level one", braceOne);
        Fg(MEF, "brace pair level two", braceTwo);
        Fg(MEF, "brace pair level three", blue);

        // Syntax (shared MEF classifications).
        Fg(MEF, "Keyword", keyword);
        Fg(MEF, "Comment", comment);
        Fg(MEF, "Excluded Code", excluded);
        Fg(MEF, "Preprocessor Keyword", preproc);
        Fg(MEF, "Operator", op);
        Fg(MEF, "Literal", codeText);
        Fg(MEF, "String", str);
        Fg(MEF, "Number", number);
        Fg(MEF, "Type", type);
        Fg(MEF, "Method", function);
        Fg(MEF, "Markup Node", tag);
        Fg(MEF, "Markup Attribute", markupAttribute);
        Fg(MEF, "Markup Attribute Value", str);
        Fg(MEF, "urlformat", linkUri);
        Fg(MEF, "NavigableSymbolFormat", blue);
        Fg(MEF, "SymbolDefinitionClassificationFormat", function);
        Fg(MEF, "SymbolReferenceClassificationFormat", blue);
        Fg(MEF, "C/C++ User Keywords", keyword);
        Fg(MEF, "string - escape character", escape);
        Fg(MEF, "Stale Code", excluded);
        Fg(MEF, "RegularExpressionClassificationFormat", regex);
        Fg(MEF, "XmlDocAttributeClassificationFormat", docAttributeValue);
        Fg(MEF, "XmlDocCommentClassificationFormat", comment);
        Fg(MEF, "XmlDocTagClassificationFormat", docTag);
        Fg(MEF, "XML Doc Comment", comment);
        Fg(MEF, "XML Doc Tag", docTag);
        Fg(MEF, "XmlDelimiterClassificationFormat", markupPunctuation);
        Fg(MEF, "XmlCommentClassificationFormat", comment);
        Fg(MEF, "XmlNameClassificationFormat", tag);
        Fg(MEF, "XmlAttributeNameClassificationFormat", markupAttribute);
        Fg(MEF, "XmlCDataSectionClassificationFormat", regex);
        Fg(MEF, "XmlProcessingInstructionClassificationFormat", comment);
        Fg(MEF, "XmlAttributeValueClassificationFormat", str);
        Fg(MEF, "XmlAttributeQuotesClassificationFormat", str);
        Fg(MEF, "XmlTextClassificationFormat", text);
        Fg(MEF, "VBUserTypeClassificationFormat", type);
        Fg(MEF, "VBExcludedCodeClassificationFormat", excluded);
        Fg(MEF, "CSS Keyword", keyword);
        Fg(MEF, "CSS Comment", comment);
        Fg(MEF, "CSS Selector", selector);
        Fg(MEF, "CSS Property Name", markupProperty);
        Fg(MEF, "CSS Property Value", text);
        Fg(MEF, "CSS String Value", str);
        Fg(MEF, "HTML Attribute Name", markupAttribute);
        Fg(MEF, "HTML Attribute Value", str);
        Fg(MEF, "HTML Comment", comment);
        Fg(MEF, "HTML Element Name", tag);
        Fg(MEF, "HTML Entity", special);
        Fg(MEF, "HTML Operator", markupOperator);
        Fg(MEF, "HTML Tag Delimiter", markupPunctuation);
        Fg(MEF, "VBScript Keyword", keyword);
        Fg(MEF, "VBScript Comment", comment);
        Fg(MEF, "VBScript Operator", op);
        Fg(MEF, "VBScript Number", number);
        Fg(MEF, "VBScript String", str);
        Fg(MEF, "VBScript Identifier", codeText);
        Fg(MEF, "VBScript Function Block Start", keyword);
        Fg(MEF, "Roslyn - Interactive Window Error Output", p.Error);
        Fg(MEF, "Roslyn - Interactive Window Output", text);

        // ---------------- Legacy language service colors ----------------
        const string LS = "Text Editor Language Service Items";
        Fg(LS, "Keyword", keyword);
        Fg(LS, "Comment", comment);
        Fg(LS, "String", str);
        Fg(LS, "Number", number);
        Fg(LS, "Operator", op);
        Fg(LS, "Excluded Code", excluded);
        Fg(LS, "Preprocessor Keyword", preproc);
        Fg(LS, "User Types", type);
        Fg(LS, "User Types(Value types)", type);
        Fg(LS, "User Types(Interfaces)", type);
        Fg(LS, "User Types(Delegates)", type);
        Fg(LS, "User Types(Enums)", enumType);
        Fg(LS, "User Types(Type parameters)", type);
        Fg(LS, "XML Doc Attribute", docAttributeValue);
        Fg(LS, "XML CData Section", regex);
        Fg(LS, "XML Comment", comment);
        Fg(LS, "String(C# @ Verbatim)", str);
        Fg(LS, "Text", codeText);
        Fg(LS, "Error", p.Error);
        Fg(LS, "XAML Text", text);
        Fg(LS, "XAML Keyword", keyword);
        Fg(LS, "XAML Delimiter", markupPunctuation);
        Fg(LS, "XAML Comment", comment);
        Fg(LS, "XAML Name", tag);
        Fg(LS, "XAML Attribute", markupAttribute);
        Fg(LS, "XAML CData Section", regex);
        Fg(LS, "XAML Processing Instruction", comment);
        Fg(LS, "XAML Attribute Value", str);
        Fg(LS, "XAML Attribute Quotes", str);
        Fg(LS, "XAML Markup Extension Class", type);
        Fg(LS, "XAML Markup Extension Parameter Name", markupProperty);
        Fg(LS, "XAML Markup Extension Parameter Value", str);
        Fg(LS, "XML Text", text);
        Fg(LS, "XML Keyword", keyword);
        Fg(LS, "XML Delimiter", markupPunctuation);
        Fg(LS, "XML Name", tag);
        Fg(LS, "XML Attribute", markupAttribute);
        Fg(LS, "XML Processing Instruction", comment);
        Fg(LS, "XML Attribute Value", str);
        Fg(LS, "XML Attribute Quotes", str);
        Fg(LS, "XSLT Keyword", keyword);
        Fg(LS, "SQL Stored Procedure", function);
        Fg(LS, "SQL System Table", type);
        Fg(LS, "SQL System Function", function);
        Fg(LS, "SQL Operator", op);
        Fg(LS, "SQL String", str);

        // ---------------- Roslyn (C# / VB) ----------------
        const string R = "Roslyn Text Editor MEF Items";
        Fg(R, "preprocessor text", codeText);
        Fg(R, "punctuation", punctuation);
        Fg(R, "string - verbatim", str);
        Fg(R, "keyword - control", control);
        Fg(R, "operator - overloaded", op);
        Fg(R, "class name", type);
        Fg(R, "delegate name", type);
        Fg(R, "enum name", enumType);
        Fg(R, "interface name", type);
        Fg(R, "module name", type);
        Fg(R, "struct name", type);
        Fg(R, "type parameter name", type);
        Fg(R, "local name", variable);
        Fg(R, "parameter name", parameter);
        Fg(R, "method name", function);
        Fg(R, "extension method name", function);
        Set(R, "inline hints", hintBg, hint);
        Fg(R, "xml doc comment - attribute name", docAttributeName);
        Fg(R, "xml doc comment - attribute quotes", docAttributeValue);
        Fg(R, "xml doc comment - attribute value", docAttributeValue);
        Fg(R, "xml doc comment - cdata section", docComment);
        Fg(R, "xml doc comment - comment", comment);
        Fg(R, "xml doc comment - delimiter", docTag);
        Fg(R, "xml doc comment - entity reference", docComment);
        Fg(R, "xml doc comment - name", docTag);
        Fg(R, "xml doc comment - processing instruction", docTag);
        Fg(R, "xml doc comment - text", docComment);
        Fg(R, "regex - comment", comment);
        Fg(R, "regex - character class", regexClass);
        Fg(R, "regex - anchor", regexOperator);
        Fg(R, "regex - quantifier", regexOperator);
        Fg(R, "regex - grouping", regex);
        Fg(R, "regex - alternation", regex);
        Fg(R, "regex - text", regex);
        Fg(R, "regex - self escaped character", regex);
        Fg(R, "regex - other escape", escape);
        Fg(R, "xml literal - attribute name", markupAttribute);
        Fg(R, "xml literal - attribute quotes", str);
        Fg(R, "xml literal - attribute value", str);
        Fg(R, "xml literal - cdata section", regex);
        Fg(R, "xml literal - comment", comment);
        Fg(R, "xml literal - delimiter", markupPunctuation);
        Set(R, "xml literal - embedded expression", activeLine, text);
        Fg(R, "xml literal - entity reference", special);
        Fg(R, "xml literal - name", tag);
        Fg(R, "xml literal - processing instruction", comment);
        Fg(R, "xml literal - text", text);

        // Roslyn classifications VS Dark leaves at plain text; Ayu colors them.
        Add(R, "field name", null, property);
        Add(R, "property name", null, property);
        Add(R, "event name", null, property);
        Add(R, "enum member name", null, variant);
        Add(R, "constant name", null, constant);
        Add(R, "namespace name", null, ns);
        Add(R, "label name", null, label);
        Add(R, "record class name", null, type);
        Add(R, "record struct name", null, type);
        Add(R, "json - comment", null, comment);
        Add(R, "json - number", null, number);
        Add(R, "json - string", null, str);
        Add(R, "json - keyword", null, constant);
        Add(R, "json - text", null, codeText);
        Add(R, "json - punctuation", null, punctuation);
        Add(R, "json - operator", null, op);
        Add(R, "json - property name", null, property);
        Add(R, "json - constructor name", null, function);

        // ---------------- C++ ----------------
        const string C = "Cpp Text Editor MEF Items";
        Fg(C, "CppMacroSemanticTokenFormat", preproc);
        Fg(C, "CppEnumSemanticTokenFormat", enumType);
        Fg(C, "CppGlobalVariableSemanticTokenFormat", variable);
        Fg(C, "CppLocalVariableSemanticTokenFormat", variable);
        Fg(C, "CppParameterSemanticTokenFormat", parameter);
        Fg(C, "CppTypeSemanticTokenFormat", type);
        Fg(C, "CppRefTypeSemanticTokenFormat", type);
        Fg(C, "CppValueTypeSemanticTokenFormat", type);
        Fg(C, "CppFunctionSemanticTokenFormat", function);
        Fg(C, "CppMemberFunctionSemanticTokenFormat", function);
        Fg(C, "CppMemberFieldSemanticTokenFormat", property);
        Fg(C, "CppStaticMemberFunctionSemanticTokenFormat", function);
        Fg(C, "CppStaticMemberFieldSemanticTokenFormat", property);
        Fg(C, "CppPropertySemanticTokenFormat", property);
        Fg(C, "CppEventSemanticTokenFormat", property);
        Fg(C, "CppClassTemplateSemanticTokenFormat", type);
        Fg(C, "CppGenericTypeSemanticTokenFormat", type);
        Fg(C, "CppFunctionTemplateSemanticTokenFormat", function);
        Fg(C, "CppNamespaceSemanticTokenFormat", ns);
        Fg(C, "CppLabelSemanticTokenFormat", label);
        Fg(C, "CppUDLRawSemanticTokenFormat", number);
        Fg(C, "CppUDLNumberSemanticTokenFormat", number);
        Fg(C, "CppUDLStringSemanticTokenFormat", str);
        Fg(C, "CppOperatorSemanticTokenFormat", op);
        Fg(C, "CppMemberOperatorSemanticTokenFormat", op);
        Fg(C, "CppNewDeleteSemanticTokenFormat", keyword);
        Fg(C, "CppControlKeywordSyntacticTokenFormat", control);
        Fg(C, "CppStringEscapeCharacterSyntacticTokenFormat", escape);
        Fg(C, "CppStringDelimiterCharacterSyntacticTokenFormat", str);
        Set(C, "CppInlineHintsFormat", hintBg, hint);
        Fg(C, "CppAttributesSyntacticTokenFormat", attribute);
        Set(C, "MarkerFormatDefinition/CppHighlightedDefinition", writeHighlight, writeHighlight);

        // ---------------- Text markers ----------------
        const string TMK = "Text Editor Text Marker Items";
        Bg(TMK, "Brace Matching (Rectangle)", braceMatch);
        Fg(TMK, "syntax error", p.Error);
        Fg(TMK, "compiler error", p.Cyan);
        Fg(TMK, "other error", p.Purple);
        Fg(TMK, "compiler warning", p.Warning);
        Fg(TMK, "information", p.Info);
        Fg(TMK, "hinted suggestion", p.TextPlaceholder);
        Bg(TMK, "Track Changes before save", p.Style("modified"));
        Bg(TMK, "Track Changes after save", p.Style("created"));
        Bg(TMK, "Definition Window Background", editorBg);
        Bg(TMK, "Refactoring Background", editorBg);
        Bg(TMK, "Code Snippet Field", p.ElementHover);
        Bg(TMK, "Code Snippet Field (Selected)", p.BorderFocused);
        Fg(TMK, "Error Message", p.Error);

        // ---------------- Tool-window text views ----------------
        // Not every text view defines every item, so these are optional.
        foreach (var key in new[] { "Output Window", "Find Results", "Command Window", "Immediate Window", "Package Manager Console", "FSharpInteractive" })
        {
            Set(key, "Plain Text", editorBg, text);
            Optional(key, "Selected Text", selection, null);
            Optional(key, "Inactive Selected Text", inactiveSelection, null);
            Optional(key, "Current List Location", p.ElementActive, text);
            Optional(key, "outlining.chevron.expanded", editorBg, p.TextPlaceholder);
            Optional(key, "outlining.chevron.collapsed", editorBg, p.TextPlaceholder);
        }

        Set("Output Window", "urlformat", editorBg, linkUri);
        Fg("Output Window", "OutputHeading", blue);
        Fg("Output Window", "OutputError", p.Error);
        Fg("Output Window", "OutputVerbose", p.TextMuted);
        Set("Output Window", "inlay hints type", hintBg, hint);
        Set("Output Window", "inlay hints parameter", hintBg, hint);
        Set("Editor Tooltip", "Plain Text", popup, text);

        // ---------------- Terminal / ANSI ----------------
        // VS Dark swaps Black/White so "black" text stays readable on a dark background.
        Bg("Ansi", "Black", text);
        Bg("Ansi", "BrightBlack", p.Style("terminal.ansi.bright_white"));
        Bg("Ansi", "White", ansiWhite);
        Bg("Ansi", "BrightWhite", p.TextMuted);
        Bg("Ansi", "Red", p.Red);
        Bg("Ansi", "BrightRed", Rgba.Parse("#f5a89d"));
        Bg("Ansi", "Green", p.Green);
        Bg("Ansi", "BrightGreen", Rgba.Parse("#e2ffa6"));
        Bg("Ansi", "Yellow", p.Yellow);
        Bg("Ansi", "BrightYellow", Rgba.Parse("#ffdd99"));
        Bg("Ansi", "Blue", p.Blue);
        Bg("Ansi", "BrightBlue", Rgba.Parse("#a6e0ff"));
        Bg("Ansi", "Magenta", p.Purple);
        Bg("Ansi", "BrightMagenta", Rgba.Parse("#ebd6ff"));
        Bg("Ansi", "Cyan", p.Cyan);
        Bg("Ansi", "BrightCyan", Rgba.Parse("#b8efdc"));
    }

    public bool TryGet(string key, string name, out Override value) => map.TryGetValue(Id(key, name), out value!);

    /// <summary>Overrides that must match a Visual Studio color (optional ones excluded).</summary>
    public IEnumerable<string> RequiredIds => map.Keys.Except(optional);

    private readonly HashSet<string> optional = new(StringComparer.Ordinal);

    private void Optional(string key, string name, Rgba? background, Rgba? foreground)
    {
        Set(key, name, background, foreground);
        optional.Add(Id(key, name));
    }

    private static string Id(string key, string name) => key + "/" + name;

    private void Set(string key, string name, Rgba? background, Rgba? foreground) =>
        map[Id(key, name)] = new Override(background, foreground);

    private void Bg(string key, string name, Rgba color) => Set(key, name, color, null);

    private void Fg(string key, string name, Rgba color) => Set(key, name, null, color);

    private void Add(string key, string name, Rgba? background, Rgba? foreground)
    {
        Set(key, name, background, foreground);
        if (!Additions.TryGetValue(key, out var list))
        {
            Additions[key] = list = [];
        }

        list.Add(name);
    }
}
