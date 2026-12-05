using System;
using System.ComponentModel.Design;
using System.Runtime.InteropServices;
using System.Threading;
using System.Windows;
using Microsoft.Internal.VisualStudio.Shell.Interop;
using Microsoft.VisualStudio;
using Microsoft.VisualStudio.PlatformUI;
using Microsoft.VisualStudio.Shell;
using Microsoft.VisualStudio.Shell.Interop;
using Task = System.Threading.Tasks.Task;

namespace AyuMirage.Theme;

/// <summary>
/// Puts Ayu Mirage into Tools &gt; Theme next to the built-in themes, with its own color swatch,
/// instead of the text-only entry Visual Studio gives to extension themes.
/// </summary>
/// <remarks>
/// The theme itself (registration and colors) lives in AyuMirage.pkgdef and works without this
/// package; the package only takes care of the menu entry.
/// </remarks>
[PackageRegistration(UseManagedResourcesOnly = true, AllowsBackgroundLoading = true)]
[Guid(ThemeIds.PackageGuidString)]
[ProvideMenuResource("Menus.ctmenu", 3)]
[ProvideAutoLoad(VSConstants.UICONTEXT.ShellInitialized_string, PackageAutoLoadFlags.BackgroundLoad)]
[ProvideBindingPath]
public sealed class AyuMirageThemePackage : AsyncPackage
{
    private IVsColorThemeService? themeService;
    private IVsRegisterPriorityCommandTarget? priorityTargets;
    private IVsUIShell? uiShell;
    private uint priorityTargetCookie;

    protected override async Task InitializeAsync(CancellationToken cancellationToken, IProgress<ServiceProgressData> progress)
    {
        await JoinableTaskFactory.SwitchToMainThreadAsync(cancellationToken);

        themeService = await GetServiceAsync(typeof(SVsColorThemeService)) as IVsColorThemeService;
        uiShell = await GetServiceAsync(typeof(SVsUIShell)) as IVsUIShell;
        if (themeService is null || await GetServiceAsync(typeof(IMenuCommandService)) is not OleMenuCommandService commands)
        {
            return;
        }

        foreach (var (themeId, commandId) in ThemeIds.OwnThemes)
        {
            var command = new OleMenuCommand((_, _) => OnApplyTheme(themeId), new CommandID(ThemeIds.CommandSet, commandId));
            command.BeforeQueryStatus += (sender, _) => OnQueryApplyTheme((OleMenuCommand)sender, themeId);
            commands.AddCommand(command);
        }

        priorityTargets = await GetServiceAsync(typeof(SVsRegisterPriorityCommandTarget)) as IVsRegisterPriorityCommandTarget;
        if (priorityTargets is not null)
        {
            ErrorHandler.ThrowOnFailure(priorityTargets.RegisterPriorityCommandTarget(0, new ThemeMenuCommandFilter(themeService), out priorityTargetCookie));
        }

        // The Theme menu stays open after a click; refresh the check mark when the theme changes.
        VSColorTheme.ThemeChanged += OnThemeChanged;
    }

    protected override void Dispose(bool disposing)
    {
        // Visual Studio disposes packages on the main thread when it shuts down.
        ThreadHelper.ThrowIfNotOnUIThread();
        if (disposing)
        {
            VSColorTheme.ThemeChanged -= OnThemeChanged;
            if (priorityTargets is not null && priorityTargetCookie != 0)
            {
                priorityTargets.UnregisterPriorityCommandTarget(priorityTargetCookie);
                priorityTargetCookie = 0;
            }
        }

        base.Dispose(disposing);
    }

    private void OnQueryApplyTheme(OleMenuCommand command, Guid themeId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();

        // Same rules as the built-in theme commands: hidden while a high-contrast theme is active,
        // checked while the theme is the current one.
        var current = themeService?.CurrentTheme?.ThemeId ?? Guid.Empty;
        var available = themeService?.Themes.GetThemeFromId(themeId) is not null
            && current != ThemeIds.HighContrast
            && !SystemParameters.HighContrast;
        command.Visible = available;
        command.Enabled = available;
        command.Checked = current == themeId;
    }

    private void OnApplyTheme(Guid themeId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (themeService is not null)
        {
            ThemeSwitcher.Apply(themeService, themeId);
        }
    }

    private void OnThemeChanged(ThemeChangedEventArgs e)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        uiShell?.UpdateCommandUI(0);
    }
}

internal static class ThemeSwitcher
{
    /// <summary>Applies a theme the way the built-in Theme menu does.</summary>
    public static void Apply(IVsColorThemeService themeService, Guid themeId)
    {
        ThreadHelper.ThrowIfNotOnUIThread();
        if (themeService.CurrentTheme.ThemeId != themeId)
        {
            themeService.Themes.GetThemeFromId(themeId)?.Apply();
        }
    }
}
