using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using BusyGarden.Wpf;
using Xunit;
using Keys = System.Windows.Input.Keyboard;

namespace LockBlock.Tests;

/// <summary>
/// Goes through the window and the menu with real keys only. The window has to be the active one for this,
/// so it is done on GitHub and never on the computer of a person: it would take the keyboard away.
/// </summary>
internal static class Keyboard
{
    internal static bool Allowed => Environment.GetEnvironmentVariable("GITHUB_ACTIONS") == "true";

    /// <summary>One of our windows has the keyboard of the computer.</summary>
    internal static bool Taken => GetWindowThreadProcessId(GetForegroundWindow(), out var owner) != 0 && owner == Environment.ProcessId;

    internal static async Task Walk(App app, MainWindow window)
    {
        Speech.Choose(LanguageChoice.English);
        List<string> problems = [];
        var list = Tests.Parts<ListBox>(window).Single();
        window.Section = 0;
        await Active(window);
        Assert.True(((ListBoxItem)list.SelectedItem).Focus());
        await Press(Key.Down); // The frame comes only to what was reached with a key.
        await Press(Key.Up);
        foreach (var section in Enumerable.Range(0, window.Count))
        {
            if (section > 0) await Press(Key.Down);
            Assert.True(section == window.Section, $"Down from section {section - 1}: {Tell((FrameworkElement)Keys.FocusedElement)} {ReferenceEquals(Keys.FocusedElement, list.SelectedItem)}\n{string.Join("\n", problems)}");
            problems.AddRange(await Around(window, $"section {section}"));
            Assert.Same(list.SelectedItem, Keys.FocusedElement); // The circle is closed.
        }

        // A tick and a choice take Space.
        window.Section = 0;
        await Pictures.Settle();
        var hint = Tests.Parts<CheckBox>(window).Last(check => check.IsVisible);
        hint.Focus();
        await Press(Key.Space);
        Assert.False(app.Settings.ShowHint);
        await Press(Key.Space);
        Assert.True(app.Settings.ShowHint);

        window.Section = 1;
        await Pictures.Settle();
        await To("Dark");
        await Press(Key.Space);
        Assert.Equal(ThemeChoice.Dark, app.Theme.Choice);

        // The question: Esc and Cancel leave everything, Enter on Reset does it.
        await To("Reset settings");
        await Press(Key.Enter);
        Assert.Equal("Cancel", Focused());
        problems.AddRange(await Around(window, "question"));
        await Press(Key.Escape);
        Assert.Equal(("Reset settings", true), (Focused(), window.IsVisible));
        await Press(Key.Enter);
        await Press(Key.Enter);
        Assert.Equal(("Reset settings", ThemeChoice.Dark), (Focused(), app.Theme.Choice));
        await Press(Key.Enter);
        await To("Reset");
        await Press(Key.Enter);
        Speech.Choose(LanguageChoice.English);
        Animations.User = false;
        Assert.Equal(("Reset settings", ThemeChoice.System), (Focused(), app.Theme.Choice));

        var menu = app.Menu!;
        (menu.Left, menu.Top) = (window.Left, 0);
        menu.Show();
        await Active(menu);
        Tests.Parts<Button>(menu).First().Focus(); // As the menu does when it opens by the icon.
        problems.AddRange(await Around(menu, "menu"));
        var first = Keys.FocusedElement;
        await Press(Key.Down);
        Assert.NotSame(first, Keys.FocusedElement);
        await Press(Key.Up);
        Assert.Same(first, Keys.FocusedElement);
        var before = app.Protection.State;
        await Press(Key.Enter);
        Assert.NotEqual(before, app.Protection.State);
        menu.Show();
        await Active(menu);
        Tests.Parts<Button>(menu).First().Focus(); // As the menu does when it opens by the icon.
        await Press(Key.Escape);
        Assert.False(menu.IsVisible);

        await Active(window);
        // With nothing to close first, Esc hides the window.
        ((ListBoxItem)list.SelectedItem).Focus();
        await Press(Key.Escape);
        Assert.False(window.IsVisible);
        window.Show();
        await Pictures.Settle();
        Assert.True(problems.Count == 0, string.Join("\n", problems));
    }

    /// <summary>Tab until it comes back to where it started.</summary>
    private static async Task<List<string>> Around(Window window, string where)
    {
        List<string> problems = [];
        List<FrameworkElement> seen = [];
        while (seen.Count < 60)
        {
            var now = (FrameworkElement)Keys.FocusedElement;
            if (seen.Contains(now))
            {
                if (seen[0] != now) problems.Add($"{where}: Tab comes back to {Tell(now)} and not to the beginning");
                break;
            }
            seen.Add(now);
            var name = UIElementAutomationPeer.CreatePeerForElement(now)?.GetName();
            if (string.IsNullOrWhiteSpace(name)) problems.Add($"{where}: no name, {Tell(now)}");
            // Busy Garden 0.7.0 has no layer for the frame in the header of a window.
            if (now.Name is not ("PART_Close" or "PART_Hide") && !Framed(now)) problems.Add($"{where}: no frame, {Tell(now)}");
            await Press(Key.Tab);
        }
        problems.AddRange(Tests.Parts<Control>(window)
            .Where(part => part is ButtonBase or TextBoxBase && part is { IsVisible: true, IsEnabled: true, TemplatedParent: null or Window } && !seen.Contains(part))
            .Select(part => $"{where}: Tab does not reach {Tell(part)}"));
        return problems;
    }

    // The frame is an adorner; a field changes its own edge. How well it is seen is for the eye:
    // in Busy Garden 0.7.0 it has the color of the main button and is lost on it.
    private static bool Framed(FrameworkElement element) => element is TextBoxBase
        ? Tests.Parts<Border>(element).Any(border => border.BorderBrush == element.FindResource("Accent"))
        : AdornerLayer.GetAdornerLayer(element)?.GetAdorners(element)?.Any(adorner => adorner.GetType().Name == "FocusVisualAdorner") == true;

    private static string Focused() => (Keys.FocusedElement as ContentControl)?.Content as string ?? "";

    private static async Task To(string name)
    {
        for (var i = 0; i < 60 && Focused() != name; i++) await Press(Key.Tab);
        Assert.Equal(name, Focused());
    }

    private static string Tell(FrameworkElement element) => $"{element.GetType().Name} {element.Name} {(element as ContentControl)?.Content as string}";

    private static async Task Active(Window window)
    {
        window.Activate();
        SetForegroundWindow(new WindowInteropHelper(window).Handle);
        await Pictures.Settle();
        Assert.True(window.IsActive && Taken, $"{window.Title} is not active, {window.IsActive}, {Taken}");
    }

    private static async Task Press(Key key)
    {
        Assert.True(Taken, $"Another program has the keyboard before {key}");
        var code = (byte)KeyInterop.VirtualKeyFromKey(key);
        var extended = key is Key.Down or Key.Up ? 1u : 0;
        keybd_event(code, 0, extended, 0);
        keybd_event(code, 0, extended | 2, 0);
        await Pictures.Settle();
    }

    [DllImport("user32.dll")] private static extern nint GetForegroundWindow();
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint window);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint window, out int process);
    [DllImport("user32.dll")] private static extern void keybd_event(byte key, byte scan, uint flags, nint extra);
}
