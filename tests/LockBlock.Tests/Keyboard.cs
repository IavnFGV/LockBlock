using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Documents;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using BusyGarden.Wpf;
using Xunit;
using Keys = System.Windows.Input.Keyboard;

namespace LockBlock.Tests;

/// <summary>
/// Only on GitHub. Here the windows would be opened outside the screen, and once such a window took the keyboard from the person at the computer.
/// </summary>
internal sealed class OnGitHubFactAttribute : FactAttribute
{
    public OnGitHubFactAttribute()
    {
        if (Environment.GetEnvironmentVariable("GITHUB_ACTIONS") != "true") Skip = "Windows and the keyboard are checked on GitHub only";
    }
}

/// <summary>
/// Goes through the window and the menu with real keys only. The window has to be the active one for this,
/// so it is done on GitHub and never on the computer of a person: it would take the keyboard away.
/// </summary>
internal static class Keyboard
{
    // What is wrong in Busy Garden 0.7.0 itself. The list is exact: a repaired one has to leave it.
    private static readonly string[] Garden =
    [
        .. from where in new[] { "section 0", "section 1", "section 2", "section 3", "section 4", "question" }
           from button in new[] { "PART_Close", "PART_Hide" } select $"{where}: no frame, Button {button}",
        "section 0: the frame has the color of the button, Button Turn protection off",
        "section 2: the frame has the color of the button, Button DownloadButton Download in browser",
        "question: the frame has the color of the button, Button Reset",
        "section 3: the frame is cut, Button AttachButton Attach a screenshot",
        "section 4: the frame is cut, Button Source code",
    ];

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
        Assert.True(problems.Order().SequenceEqual(Garden.Order()),
            $"New:\n{string.Join("\n", problems.Except(Garden))}\nRepaired:\n{string.Join("\n", Garden.Except(problems))}");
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
            if (!Framed(now)) problems.Add($"{where}: no frame, {Tell(now)}");
            else if (now is Button { Background: SolidColorBrush fill } && fill.Color == ((SolidColorBrush)now.FindResource("Accent")).Color)
                problems.Add($"{where}: the frame has the color of the button, {Tell(now)}");
            if (Cut(now)) problems.Add($"{where}: the frame is cut, {Tell(now)}");
            await Press(Key.Tab);
        }
        problems.AddRange(Tests.Parts<Control>(window)
            .Where(part => part is ButtonBase or TextBoxBase && part is { IsVisible: true, IsEnabled: true, TemplatedParent: null or Window } && !seen.Contains(part))
            .Select(part => $"{where}: Tab does not reach {Tell(part)}"));
        return problems;
    }

    // The frame lies on the edge of the element, and the nearest page that scrolls cuts it.
    private static bool Cut(FrameworkElement element)
    {
        DependencyObject? at = element;
        while (at != null && at is not ScrollContentPresenter) at = VisualTreeHelper.GetParent(at);
        if (at is not ScrollContentPresenter page) return false;
        var place = element.TransformToAncestor(page).TransformBounds(new(element.RenderSize));
        return place.Left < -.5 || place.Top < -.5 || place.Right > page.ActualWidth + .5 || place.Bottom > page.ActualHeight + .5;
    }

    // The frame is an adorner; a field changes its own edge.
    private static bool Framed(FrameworkElement element) => element is TextBoxBase
        ? Tests.Parts<Border>(element).Any(border => border.BorderBrush == element.FindResource("Accent"))
        : AdornerLayer.GetAdornerLayer(element)?.GetAdorners(element)?.Any(adorner => adorner.GetType().Name == "FocusVisualAdorner") == true;

    private static string Focused() => (Keys.FocusedElement as ContentControl)?.Content as string ?? "";

    private static async Task To(string name)
    {
        for (var i = 0; i < 60 && Focused() != name; i++) await Press(Key.Tab);
        Assert.Equal(name, Focused());
    }

    private static string Tell(FrameworkElement element) =>
        string.Join(" ", new[] { element.GetType().Name, element.Name, (element as ContentControl)?.Content as string }.Where(part => !string.IsNullOrEmpty(part)));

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
