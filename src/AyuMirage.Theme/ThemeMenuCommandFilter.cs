using System;
using System.Collections.Generic;
using System.Linq;
using System.Runtime.InteropServices;
using System.Windows;
using Microsoft.Internal.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.OLE.Interop;
using Microsoft.VisualStudio.Shell;

namespace AyuMirage.Theme;

/// <summary>
/// Priority command target that keeps Ayu Mirage out of the dynamic, text-only part of
/// Tools &gt; Theme, because the package adds its own iconed command for it.
/// </summary>
/// <remarks>
/// Visual Studio lists custom themes as command ids 0x100, 0x101, ... in name order. Hiding only
/// the Ayu Mirage slot is not enough (an invisible dynamic item can end the list), so this target
/// answers the whole range with the same list minus Ayu Mirage, and hides the one slot that the
/// built-in handler would otherwise fill with its last entry. Whenever something is unexpected it
/// returns OLECMDERR_E_NOTSUPPORTED, which leaves the menu to Visual Studio.
/// </remarks>
internal sealed class ThemeMenuCommandFilter : IOleCommandTarget
{
    private const int NotSupported = (int)Constants.OLECMDERR_E_NOTSUPPORTED;
    private const uint TextName = (uint)OLECMDTEXTF.OLECMDTEXTF_NAME;

    private readonly IVsColorThemeService themeService;

    public ThemeMenuCommandFilter(IVsColorThemeService themeService) => this.themeService = themeService;

    public int QueryStatus(ref Guid pguidCmdGroup, uint cCmds, OLECMD[] prgCmds, IntPtr pCmdText)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (pguidCmdGroup != ThemeIds.ThemeSwitcherCommands || cCmds != 1 || prgCmds[0].cmdID < ThemeIds.FirstCustomThemeCommand)
        {
            return NotSupported;
        }

        try
        {
            var themes = GetDynamicMenuThemes();
            if (themes is null)
            {
                return NotSupported;
            }

            var index = prgCmds[0].cmdID - ThemeIds.FirstCustomThemeCommand;
            if (index < themes.Count)
            {
                var theme = themes[(int)index];
                var flags = OLECMDF.OLECMDF_SUPPORTED | OLECMDF.OLECMDF_ENABLED;
                if (theme.ThemeId == themeService.CurrentTheme.ThemeId)
                {
                    flags |= OLECMDF.OLECMDF_LATCHED;
                }

                prgCmds[0].cmdf = (uint)flags;
                SetCommandText(pCmdText, theme.Name);
                return VSConstants.S_OK;
            }

            if (index == themes.Count)
            {
                // Visual Studio's own list is one entry longer (it still contains Ayu Mirage).
                prgCmds[0].cmdf = (uint)(OLECMDF.OLECMDF_SUPPORTED | OLECMDF.OLECMDF_INVISIBLE);
                return VSConstants.S_OK;
            }

            return NotSupported;
        }
        catch (Exception ex) when (!ErrorHandler.IsCriticalException(ex))
        {
            return NotSupported;
        }
    }

    public int Exec(ref Guid pguidCmdGroup, uint nCmdID, uint nCmdexecopt, IntPtr pvaIn, IntPtr pvaOut)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (pguidCmdGroup != ThemeIds.ThemeSwitcherCommands || nCmdID < ThemeIds.FirstCustomThemeCommand)
        {
            return NotSupported;
        }

        try
        {
            var themes = GetDynamicMenuThemes();
            var index = nCmdID - ThemeIds.FirstCustomThemeCommand;
            if (themes is null || index >= themes.Count)
            {
                return NotSupported;
            }

            ThemeSwitcher.Apply(themeService, themes[(int)index].ThemeId);
            return VSConstants.S_OK;
        }
        catch (Exception ex) when (!ErrorHandler.IsCriticalException(ex))
        {
            return NotSupported;
        }
    }

    /// <summary>
    /// The dynamic theme list exactly as Visual Studio builds it, without Ayu Mirage; or null when
    /// Visual Studio's list does not contain Ayu Mirage (nothing to fix) or shows high-contrast themes.
    /// </summary>
    private List<MenuTheme>? GetDynamicMenuThemes()
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (SystemParameters.HighContrast)
        {
            return null;
        }

        var containsAyuMirage = false;
        var themes = new List<MenuTheme>();
        foreach (IVsColorTheme theme in themeService.Themes)
        {
            var id = theme.ThemeId;
            if (ThemeIds.StaticMenuThemes.Contains(id) || !theme.IsUserVisible)
            {
                continue;
            }

            if (id == ThemeIds.AyuMirage)
            {
                containsAyuMirage = true;
                continue;
            }

            themes.Add(new MenuTheme(id, theme.Name));
        }

        // Same order as Visual Studio's own list (a stable sort by name).
        return containsAyuMirage
            ? themes.OrderBy(theme => theme.Name, StringComparer.CurrentCultureIgnoreCase).ToList()
            : null;
    }

    private sealed class MenuTheme(Guid themeId, string name)
    {
        public Guid ThemeId { get; } = themeId;

        public string Name { get; } = name;
    }

    /// <summary>Writes <paramref name="text"/> into an OLECMDTEXT buffer (cmdtextf, cwActual, cwBuf, rgwz).</summary>
    private static void SetCommandText(IntPtr pCmdText, string text)
    {
        if (pCmdText == IntPtr.Zero || (uint)Marshal.ReadInt32(pCmdText) != TextName)
        {
            return;
        }

        var capacity = Marshal.ReadInt32(pCmdText, 8);
        if (capacity <= 0)
        {
            return;
        }

        var length = Math.Min(text.Length, capacity - 1);
        var chars = text.ToCharArray(0, length);
        var buffer = pCmdText + 12;
        Marshal.Copy(chars, 0, buffer, length);
        Marshal.WriteInt16(buffer, length * sizeof(char), 0);
        Marshal.WriteInt32(pCmdText, 4, length);
    }
}
