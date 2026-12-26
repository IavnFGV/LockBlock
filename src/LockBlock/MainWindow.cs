using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Shapes;
using BusyGarden.Motion;
using BusyGarden.Wpf;
using BusyGarden.Wpf.Pages;

namespace LockBlock;

/// <summary>Protection with its settings, the look, updates, messages to the developer and what the program is.</summary>
internal sealed class MainWindow : BusyGardenWindow
{
    private readonly App app;
    private readonly LanternHeader header;
    private readonly ListBox sections = new();
    private readonly Grid pages = new() { Margin = new Thickness(22, 18, 14, 18) };
    private readonly UpdatePage updates = new();
    private readonly FeedbackPage feedback = new();
    private readonly ListBoxItem update;
    private readonly Ellipse dot = new() { Width = 8, Height = 8, Margin = new Thickness(8, 0, 0, 0) };
    private readonly TextBlock state = Block("PageText"), about = Block("NoteText");
    private readonly Button turn = new() { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Border oldCopy = new() { Margin = new Thickness(0, 12, 0, 0) };
    private readonly List<Action> drawn = []; // Every text and every choice, to draw them again in another language or after a reset.

    internal MainWindow(App app)
    {
        this.app = app;
        Draw(() => Title = Phrases.Name);
        (Width, Height, MinWidth, MinHeight) = (792, 592, 672, 492);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        (CanHide, HideOnClose) = (true, true);
        header = new LanternHeader(app.Lantern, RayMotion.Current);
        Sign = new FlowerSign { BloomOnHover = true, Stage = header };

        sections.SetResourceReference(StyleProperty, "SectionList");
        Draw(() => AutomationProperties.SetName(sections, Speech.Text("sections.name")));
        sections.SelectionChanged += (_, e) => { if (e.Source == sections) Turn(); };
        Moves.SetPages(pages, true);

        var services = app.Services;
        var source = new UpdateSource(services.App, services.Checker)
        {
            Download = services.Download, Install = services.Install,
            Daily = () => app.Settings.CheckUpdates, DailyChosen = on => { app.Settings.CheckUpdates = on; app.Keep(); },
            Close = () => { app.End("update"); return Task.CompletedTask; },
            Installing = Unfolding.Movie(), Report = Write,
        };
        void Connect() => updates.Connect(source);
        Connect();
        updates.Checked += services.Told;
        services.Found += Connect;
        services.Checked += Mark;
        Speech.Changed += Redraw;
        Closed += (_, _) =>
        {
            services.Found -= Connect;
            services.Checked -= Mark;
            Speech.Changed -= Redraw;
        };
        Draw(() => feedback.Connect(services.Feedback, Speech.Text("feedback.journal")));

        Add("power", () => Speech.Text("sections.protection"), Scroll(Protection()));
        Add("view", () => Speech.Text("sections.view"), Scroll(Look()));
        update = Add("update", () => Speech.Text("sections.update"), updates, dot);
        Add("write", () => Speech.Text("sections.write"), feedback);
        Add("about", () => Speech.Text("sections.about"), About(services));
        dot.SetResourceReference(Shape.FillProperty, "Accent");
        Draw(Mark);

        var version = Words(() => Speech.Text("app.version", UpdatePage.Title(services.App.Version)), "NoteText");
        version.Margin = new Thickness(10, 4, 10, 8);
        DockPanel.SetDock(version, Dock.Bottom);
        var border = new Border { Width = 200, BorderThickness = new Thickness(0, 0, 1, 0), Child = new DockPanel { Margin = new Thickness(8, 10, 8, 10), Children = { version, sections } } };
        border.SetResourceReference(Border.BorderBrushProperty, "Line");
        DockPanel.SetDock(border, Dock.Left);
        Content = new DockPanel { Children = { border, pages } };
        Draw(ShowState);
        Section = 0;
    }

    internal int Count => pages.Children.Count;
    internal int Section { get => sections.SelectedIndex; set => sections.SelectedIndex = value; }

    private void Draw(Action draw)
    {
        drawn.Add(draw);
        draw();
    }

    private void Redraw() => drawn.ForEach(draw => draw());

    /// <summary>The program ends: a download stops and goes on next time.</summary>
    internal void Stop() => updates.Stop();

    /// <summary>The program has opened again after an installation that did not work.</summary>
    internal void UpdateFailed(string problem)
    {
        Section = pages.Children.IndexOf(updates);
        updates.Failed(problem);
    }

    private void Write(string words)
    {
        Section = pages.Children.IndexOf(feedback);
        feedback.Problem(words);
    }

    /// <summary>Protection has changed here, in the menu or by a refusal of Windows.</summary>
    internal void ShowState()
    {
        var now = app.Protection.State;
        Moves.Words(state, Phrases.State(now));
        Moves.Words(about, Phrases.About(now, app.Protection.Since));
        turn.Content = Phrases.Action(now);
    }

    private ListBoxItem Add(string icon, Func<string> name, FrameworkElement page, FrameworkElement? mark = null)
    {
        var row = new DockPanel();
        if (mark != null) { DockPanel.SetDock(mark, Dock.Right); row.Children.Add(mark); }
        var text = new TextBlock { TextWrapping = TextWrapping.Wrap };
        row.Children.Add(text);
        var item = new ListBoxItem { Content = row };
        BusyGarden.Wpf.Sign.SetIcon(item, icon); // Sign alone is the flower of this window.
        Draw(() =>
        {
            text.Text = name();
            AutomationProperties.SetName(item, name());
        });
        sections.Items.Add(item);
        page.Visibility = Visibility.Collapsed;
        if (page is UserControl) page.Margin = new Thickness(0, 0, 8, 0);
        pages.Children.Add(page);
        return item;
    }

    private void Turn()
    {
        for (var i = 0; i < pages.Children.Count; i++) pages.Children[i].Visibility = i == Section ? Visibility.Visible : Visibility.Collapsed;
        if (IsVisible) header.PageChosen(Animations.Now);
        if (pages.Children[Section] == feedback) app.Services.Gather();
        if (pages.Children[Section] == updates && !app.Demo && !app.Still) updates.Begin();
    }

    private void Mark()
    {
        Moves.SetDot(dot, app.Services.HasUpdate);
        AutomationProperties.SetName(update, app.Services.HasUpdate ? Speech.Text("sections.update-new") : Speech.Text("sections.update"));
    }

    private static ScrollViewer Scroll(UIElement content) => new() { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false, Margin = new Thickness(-10, 0, 0, 0) };

    private StackPanel Protection()
    {
        var panel = Page();
        turn.SetResourceReference(StyleProperty, "Primary");
        turn.Click += (_, _) => app.Protection.Toggle();
        about.Margin = new Thickness(0, 4, 0, 0);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0), Children = { state, about, turn } };
        var sign = new FlowerSign { Width = 170, Height = 170, BloomOnHover = true, Stage = app.Lantern };
        DockPanel.SetDock(sign, Dock.Left);
        panel.Children.Add(new DockPanel { Children = { sign, words } });

        oldCopy.SetResourceReference(StyleProperty, "WarningBar");
        oldCopy.Child = Words(() => Speech.Text("work.old-copy"), "BodyText");
        panel.Children.Add(oldCopy);

        Head(panel, () => Speech.Text("work.title"));
        Check(panel, () => Speech.Text("work.at-start"), () => app.Settings.ProtectAtStart, on => app.Settings.ProtectAtStart = on);
        var start = Check(panel, () => Speech.Text("work.with-windows"), () => app.WithWindows, on => app.WithWindows = on);
        Check(panel, () => Speech.Text("work.hint"), () => app.Settings.ShowHint, on => app.Settings.ShowHint = on);
        var note = Words(() => Speech.Text("work.limits"), "NoteText");
        note.Margin = new Thickness(0, 14, 0, 0);
        panel.Children.Add(note);

        void Look()
        {
            oldCopy.Visibility = app.OldRuns ? Visibility.Visible : Visibility.Collapsed;
            start.IsChecked = app.WithWindows; // It can be turned off in Windows too.
        }
        Look();
        Activated += (_, _) => Look();
        return panel;
    }

    private StackPanel Look()
    {
        var panel = Page();
        Head(panel, () => Speech.Text("view.theme"));
        Choices(panel, "Themes", [(ThemeChoice.System, () => Speech.Text("view.as-windows")), (ThemeChoice.Light, () => Speech.Text("view.light")), (ThemeChoice.Dark, () => Speech.Text("view.dark"))],
            () => app.Theme.Choice, choice => { app.Settings.Theme = choice.ToString(); app.Theme.Choose(choice); });
        var colors = new Border { Margin = new Thickness(0, 6, 0, 0) };
        Draw(() =>
        {
            var pairs = new PairPicker(); // It has its language from the beginning.
            pairs.Chosen += id => { app.Settings.Pair = id; app.Keep(); };
            colors.Child = pairs;
        });
        panel.Children.Add(colors);

        Head(panel, () => Speech.Text("view.language"));
        Choices(panel, "Languages", [(LanguageChoice.System, () => Speech.Text("view.as-windows")), (LanguageChoice.Russian, () => "Русский"), (LanguageChoice.English, () => "English")],
            () => Speech.Choice, choice => { app.Settings.Language = choice.ToString(); Speech.Choose(choice); });
        Head(panel, () => Speech.Text("view.motion"));
        Check(panel, () => Speech.Text("view.animation"), () => app.Settings.Animation, on => Animations.User = app.Settings.Animation = on);
        AddReset(panel);
        return panel;
    }

    /// <summary>Asks whether to reset the settings, or takes the question away.</summary>
    internal Action<bool> AskReset { get; private set; } = null!;

    /// <summary>One question in the place of the button.</summary>
    private void AddReset(Panel panel)
    {
        var ask = MakeButton(() => Speech.Text("reset.ask"), "Quiet");
        (ask.HorizontalAlignment, ask.Margin) = (HorizontalAlignment.Left, new Thickness(-10, 20, 0, 0)); // The text and not the edge stands in line.
        var (yes, no) = (MakeButton(() => Speech.Text("reset.yes"), "Primary"), MakeButton(() => Speech.Text("reset.cancel")));
        (yes.Padding, no.Margin) = (new Thickness(18, 0, 18, 0), new Thickness(6, 4, 0, 4));
        var words = Words(() => Speech.Text("reset.question"), "BodyText");
        AutomationProperties.SetLiveSetting(words, AutomationLiveSetting.Assertive);
        var question = new StackPanel { Margin = new Thickness(0, 20, 0, 0), Children = { words, new WrapPanel { Margin = new Thickness(0, 8, 0, 0), Children = { yes, no } } } };
        var done = Block("NoteText");
        Draw(() => done.Text = ""); // Another language takes the old answer away.
        AutomationProperties.SetLiveSetting(done, AutomationLiveSetting.Polite);

        void Turn(bool asking)
        {
            (question.Visibility, ask.Visibility) = asking ? (Visibility.Visible, Visibility.Collapsed) : (Visibility.Collapsed, Visibility.Visible);
            done.Text = "";
            var next = asking ? no : ask;
            if (IsActive) next.Focus(); // A window for pictures must not take the keyboard from the user.
            if (!asking) return;
            question.UpdateLayout();
            question.BringIntoView();
        }
        question.Visibility = Visibility.Collapsed;
        AskReset = Turn;
        ask.Click += (_, _) => Turn(true);
        no.Click += (_, _) => Turn(false);
        yes.Click += (_, _) =>
        {
            var saved = app.Reset();
            Turn(false);
            done.Text = saved ? Speech.Text("reset.done") : Speech.Text("reset.unsaved");
            done.UpdateLayout();
            done.BringIntoView();
        };
        question.KeyDown += (_, e) => // Esc answers the question and does not hide the window.
        {
            if (e.Key != Key.Escape) return;
            e.Handled = true;
            Turn(false);
        };
        panel.Children.Add(ask);
        panel.Children.Add(question);
        panel.Children.Add(done);
    }

    private static StackPanel Page() => new() { Margin = new Thickness(10, 0, 8, 0) }; // At the left a frame of the focus has its place.

    private static TextBlock Block(string style)
    {
        var block = new TextBlock { TextWrapping = TextWrapping.Wrap };
        block.SetResourceReference(StyleProperty, style);
        return block;
    }

    private TextBlock Words(Func<string> text, string style)
    {
        var words = Block(style);
        Draw(() => words.Text = text());
        return words;
    }

    private void Head(Panel panel, Func<string> text)
    {
        var head = Words(text, "SectionText");
        head.Margin = new Thickness(0, panel.Children.Count == 0 ? 0 : 20, 0, 4);
        panel.Children.Add(head);
    }

    private Button MakeButton(Func<string> text, string? style = null)
    {
        var button = new Button();
        if (style != null) button.SetResourceReference(StyleProperty, style);
        Draw(() => button.Content = text());
        return button;
    }

    /// <param name="change">It may not work, so the tick shows what has come of it.</param>
    private CheckBox Check(Panel panel, Func<string> text, Func<bool> read, Action<bool> change)
    {
        var check = new CheckBox { Margin = new Thickness(0, 4, 0, 4) };
        Draw(() => (check.Content, check.IsChecked) = (text(), read()));
        void Take(bool on)
        {
            if (read() == on) return;
            change(on);
            app.Keep();
            check.IsChecked = read();
        }
        check.Checked += (_, _) => Take(true);
        check.Unchecked += (_, _) => Take(false);
        panel.Children.Add(check);
        return check;
    }

    private void Choices<T>(Panel panel, string group, (T Value, Func<string> Name)[] all, Func<T> read, Action<T> choose) where T : struct
    {
        var row = new WrapPanel();
        foreach (var (value, name) in all)
        {
            var button = new RadioButton { GroupName = group, Margin = new Thickness(0, 0, 6, 0) };
            button.SetResourceReference(StyleProperty, "PaletteChoice");
            Draw(() =>
            {
                button.Content = name();
                AutomationProperties.SetName(button, name());
                button.IsChecked = value.Equals(read());
            });
            button.Checked += (_, _) =>
            {
                if (value.Equals(read())) return;
                choose(value);
                app.Keep();
            };
            row.Children.Add(button);
        }
        panel.Children.Add(row);
    }

    private AboutPage About(Services services)
    {
        var page = new AboutPage();
        var sign = new FlowerSign { BloomOnHover = true, Stage = app.Lantern };
        Draw(() => page.Connect(new AboutInfo(Speech.Text("app.own-name"), Speech.Text("about.purpose"), services.App.Version, Speech.Text("about.story"))
        {
            Network = Speech.Text("about.network"),
            Licenses = Speech.Text("about.licence"),
            Links = [(Speech.Text("about.source"), new Uri("https://github.com/" + services.App.Repo)), (Speech.Text("about.garden"), new Uri("https://github.com/IavnFGV/busy-garden"))],
        }, sign));
        return page;
    }
}
