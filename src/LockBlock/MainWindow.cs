using System.Windows;
using System.Windows.Automation;
using System.Windows.Controls;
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
    private readonly ListBoxItem update;
    private readonly Ellipse dot = new() { Width = 8, Height = 8, Margin = new Thickness(8, 0, 0, 0) };
    private readonly TextBlock state = Words("", "PageText"), about = Words("", "NoteText");
    private readonly Button turn = new() { HorizontalAlignment = HorizontalAlignment.Left, Margin = new Thickness(0, 12, 0, 0) };
    private readonly Border oldCopy = new() { Margin = new Thickness(0, 12, 0, 0) };

    internal MainWindow(App app)
    {
        this.app = app;
        Title = Phrases.Name;
        (Width, Height, MinWidth, MinHeight) = (792, 592, 672, 492);
        WindowStartupLocation = WindowStartupLocation.CenterScreen;
        CanHide = true;
        header = new LanternHeader(app.Lantern, RayMotion.Current);
        Sign = new FlowerSign { BloomOnHover = true, Stage = header };

        sections.SetResourceReference(StyleProperty, "SectionList");
        AutomationProperties.SetName(sections, Speech.Of("Разделы", "Sections"));
        sections.SelectionChanged += (_, e) => { if (e.Source == sections) Turn(); };
        Moves.SetPages(pages, true);

        var services = app.Services;
        updates.Connect(new UpdateSource(services.App, services.Checker) { Download = services.Download, Install = services.Install });
        updates.Checked += services.Told;
        services.Checked += Mark;
        Closed += (_, _) => services.Checked -= Mark;
        var feedback = new FeedbackPage();
        feedback.Connect(services.Feedback, Speech.Of("В журнале только время, когда защита включалась и выключалась, и ошибки. Что у вас на экране, программа не знает.",
            "The journal has only the times when protection went on and off, and errors. The program does not know what is on your screen."));

        Add("power", Speech.Of("Защита", "Protection"), Scroll(Protection()));
        Add("view", Speech.Of("Вид", "Look"), Scroll(Look()));
        update = Add("update", Speech.Of("Обновление", "Update"), updates, dot);
        Add("write", Speech.Of("Написать разработчику", "Write to the developer"), feedback);
        Add("about", Speech.Of("О программе", "About"), About(services));
        dot.SetResourceReference(Shape.FillProperty, "Accent");
        Mark();

        var version = Words(Speech.Of($"Версия {UpdatePage.Title(services.App.Version)}", $"Version {UpdatePage.Title(services.App.Version)}"), "NoteText");
        version.Margin = new Thickness(10, 4, 10, 8);
        DockPanel.SetDock(version, Dock.Bottom);
        var border = new Border { Width = 200, BorderThickness = new Thickness(0, 0, 1, 0), Child = new DockPanel { Margin = new Thickness(8, 10, 8, 10), Children = { version, sections } } };
        border.SetResourceReference(Border.BorderBrushProperty, "Line");
        DockPanel.SetDock(border, Dock.Left);
        Content = new DockPanel { Children = { border, pages } };
        ShowState();
        Section = 0;
    }

    internal int Count => pages.Children.Count;
    internal int Section { get => sections.SelectedIndex; set => sections.SelectedIndex = value; }

    /// <summary>The program ends: a download stops and goes on next time.</summary>
    internal void Stop() => updates.Stop();

    /// <summary>Protection has changed here, in the menu or by a refusal of Windows.</summary>
    internal void ShowState()
    {
        var now = app.Protection.State;
        Moves.Words(state, Phrases.State(now));
        Moves.Words(about, Phrases.About(now, app.Protection.Since));
        turn.Content = Phrases.Action(now);
    }

    private ListBoxItem Add(string icon, string name, FrameworkElement page, FrameworkElement? mark = null)
    {
        var row = new DockPanel();
        if (mark != null) { DockPanel.SetDock(mark, Dock.Right); row.Children.Add(mark); }
        row.Children.Add(new TextBlock { Text = name, TextWrapping = TextWrapping.Wrap });
        var item = new ListBoxItem { Content = row };
        BusyGarden.Wpf.Sign.SetIcon(item, icon); // Sign alone is the flower of this window.
        AutomationProperties.SetName(item, name);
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
        if (pages.Children[Section] == updates && !app.Demo && !app.Still) updates.Begin();
    }

    private void Mark()
    {
        Moves.SetDot(dot, app.Services.HasUpdate);
        AutomationProperties.SetName(update, app.Services.HasUpdate ? Speech.Of("Обновление, есть новая версия", "Update, there is a new version") : Speech.Of("Обновление", "Update"));
    }

    private static ScrollViewer Scroll(UIElement content) => new() { Content = content, VerticalScrollBarVisibility = ScrollBarVisibility.Auto, Focusable = false };

    private StackPanel Protection()
    {
        var settings = app.Settings;
        var panel = Page();
        turn.SetResourceReference(StyleProperty, "Primary");
        turn.Click += (_, _) => app.Protection.Toggle();
        about.Margin = new Thickness(0, 4, 0, 0);
        var words = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(16, 0, 0, 0), Children = { state, about, turn } };
        var sign = new FlowerSign { Width = 170, Height = 170, BloomOnHover = true, Stage = app.Lantern };
        DockPanel.SetDock(sign, Dock.Left);
        panel.Children.Add(new DockPanel { Children = { sign, words } });

        oldCopy.SetResourceReference(StyleProperty, "WarningBar");
        oldCopy.Child = Words(Speech.Of("Ещё работает прежний LockBlock. Закройте его: щёлкните по его значку у часов правой кнопкой и выберите Exit. Пока он включён, экран не погаснет, что бы ни показывал Физалис.",
            "The old LockBlock is still running. Close it: right-click its icon near the clock and choose Exit. While it is on, the screen stays on whatever Busy Physalis shows."), "BodyText");
        panel.Children.Add(oldCopy);

        Head(panel, Speech.Of("Работа", "Work"));
        Check(panel, Speech.Of("Включать защиту при запуске", "Turn protection on at start"), settings.ProtectAtStart, on => settings.ProtectAtStart = on);
        var start = Check(panel, Speech.Of("Запускать вместе с Windows", "Start with Windows"), !app.Demo && !app.Still && StartupRegistration.IsEnabled(), null);
        Check(panel, Speech.Of("Показывать подсказку у часов", "Show a hint near the clock"), settings.ShowHint, on => settings.ShowHint = on);
        var note = Note(panel, Speech.Of("Мышь и клавиатуру программа не трогает. Запрет организации или удалённого рабочего стола бывает сильнее: тогда экран всё же закроется.",
            "The program does not touch the mouse or the keyboard. A rule of your organization or of a remote desktop may be stronger: then the screen locks anyway."));
        note.Margin = new Thickness(0, 14, 0, 0);

        var changing = false;
        void Start()
        {
            if (changing || app.Demo || app.Still) return;
            changing = true;
            if (!StartupRegistration.SetEnabled(start.IsChecked == true)) start.IsChecked = StartupRegistration.IsEnabled();
            changing = false;
        }
        start.Checked += (_, _) => Start();
        start.Unchecked += (_, _) => Start();
        void Look()
        {
            oldCopy.Visibility = app.OldRuns ? Visibility.Visible : Visibility.Collapsed;
            if (app.Demo || app.Still) return;
            changing = true;
            start.IsChecked = StartupRegistration.IsEnabled(); // It can be turned off in Windows too.
            changing = false;
        }
        Look();
        Activated += (_, _) => Look();
        return panel;
    }

    private StackPanel Look()
    {
        var settings = app.Settings;
        var panel = Page();
        Head(panel, Speech.Of("Тема и цвета", "Theme and colors"));
        Choices(panel, "Themes", [(ThemeChoice.System, Speech.Of("Как в Windows", "As in Windows")), (ThemeChoice.Light, Speech.Of("Светлый", "Light")), (ThemeChoice.Dark, Speech.Of("Тёмный", "Dark"))],
            app.Theme.Choice, choice => { settings.Theme = choice.ToString(); app.Theme.Choose(choice); });
        var colors = new PairPicker { Margin = new Thickness(0, 6, 0, 0) };
        colors.Chosen += id => { settings.Pair = id; settings.Save(); };
        panel.Children.Add(colors);

        Head(panel, Speech.Of("Язык", "Language"));
        Choices(panel, "Languages", [(LanguageChoice.System, Speech.Of("Как в Windows", "As in Windows")), (LanguageChoice.Russian, "Русский"), (LanguageChoice.English, "English")],
            Speech.Choice, choice => { settings.Language = choice.ToString(); Dispatcher.BeginInvoke(() => app.Retell(choice)); });
        Head(panel, Speech.Of("Движение", "Motion"));
        Check(panel, Speech.Of("Анимация", "Animation"), settings.Animation, on => Animations.User = settings.Animation = on);
        return panel;
    }

    private static StackPanel Page() => new() { Margin = new Thickness(0, 0, 8, 0) };

    private static TextBlock Words(string text, string style)
    {
        var words = new TextBlock { Text = text, TextWrapping = TextWrapping.Wrap };
        words.SetResourceReference(StyleProperty, style);
        return words;
    }

    private static void Head(Panel panel, string text)
    {
        var head = Words(text, "SectionText");
        head.Margin = new Thickness(0, panel.Children.Count == 0 ? 0 : 20, 0, 4);
        panel.Children.Add(head);
    }

    private static TextBlock Note(Panel panel, string text)
    {
        var note = Words(text, "NoteText");
        panel.Children.Add(note);
        return note;
    }

    private CheckBox Check(Panel panel, string text, bool on, Action<bool>? change)
    {
        var check = new CheckBox { Content = text, IsChecked = on, Margin = new Thickness(0, 4, 0, 4) };
        if (change != null)
        {
            check.Checked += (_, _) => { change(true); app.Settings.Save(); };
            check.Unchecked += (_, _) => { change(false); app.Settings.Save(); };
        }
        panel.Children.Add(check);
        return check;
    }

    private void Choices<T>(Panel panel, string group, (T Value, string Name)[] all, T now, Action<T> choose) where T : struct
    {
        var row = new WrapPanel();
        foreach (var (value, name) in all)
        {
            var button = new RadioButton { GroupName = group, Content = name, IsChecked = value.Equals(now), Margin = new Thickness(0, 0, 6, 0) };
            button.SetResourceReference(StyleProperty, "PaletteChoice");
            AutomationProperties.SetName(button, name);
            button.Checked += (_, _) => { choose(value); app.Settings.Save(); };
            row.Children.Add(button);
        }
        panel.Children.Add(row);
    }

    private AboutPage About(Services services)
    {
        var page = new AboutPage();
        page.Connect(new AboutInfo(Speech.Of("Физалис", "Physalis"), Speech.Of("Не даёт экрану погаснуть, а компьютеру заснуть.", "Keeps the screen on and the computer awake."), services.App.Version,
            Speech.Of(
                "Физалис – растение-фонарик: ягода спрятана внутри оранжевой чашечки. В Японии на празднике Обон такие фонарики приносят, чтобы души предков нашли дорогу. Программа тоже держит свет: пока фонарик горит, экран не гаснет. Её герой – сам фонарик.",
                "Physalis is a lantern plant: its berry hides inside an orange husk. In Japan such lanterns are offered at the Bon Festival to help guide the souls of the dead. The program keeps a light on too: while the lantern burns, the screen does not go dark. Its hero is the lantern itself."))
        {
            Licenses = Speech.Of("Лицензия AGPL-3.0.", "Licence AGPL-3.0."),
            Links = [(Speech.Of("Исходный код", "Source code"), new Uri("https://github.com/" + services.App.Repo)), (Speech.Of("Деловой сад", "Busy Garden"), new Uri("https://github.com/IavnFGV/busy-garden"))],
        }, new FlowerSign { BloomOnHover = true, Stage = app.Lantern });
        return page;
    }
}
