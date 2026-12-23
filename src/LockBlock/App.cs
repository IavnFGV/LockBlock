using System.Windows;
using BusyGarden.Motion;
using BusyGarden.Support;
using BusyGarden.Wpf;

namespace LockBlock;

/// <summary>The lantern near the clock, its menu and window, and the protection they show.</summary>
internal sealed class App(bool demo, bool updated, OldCopy? old) : Application
{
    private readonly PowerRequestManager power = new();
    private LanternState lantern = null!;
    private TrayIcon? tray;
    private TrayMenu? menu;
    private TrayHint? hint;
    private MainWindow? window;
    private bool closing;

    internal AppSettings Settings { get; private set; } = new();
    internal Protection Protection { get; private set; } = null!;
    internal Services Services { get; private set; } = null!;
    internal Theme Theme { get; private set; } = null!;

    /// <summary>The lanterns of the window, of the menu, of the hint and near the clock show the same.</summary>
    internal ILanternStage Lantern => lantern;
    internal bool Demo => demo;
    internal bool OldRuns => old?.Runs == true;

    /// <summary>Only pictures are needed: no icon near the clock, and Windows is not asked for anything.</summary>
    internal bool Still { get; init; }

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        ShutdownMode = ShutdownMode.OnExplicitShutdown;
        if (Still) return;
        var first = !AppSettings.Exist;
        Settings = AppSettings.Load();
        if (first) Settings.Save();
        Prepare(demo, power.Enable, power.Disable);
        Animations.User = Settings.Animation;
        DispatcherUnhandledException += (_, error) =>
        {
            Services.Log("crash", error.Exception);
            error.Handled = tray != null; // Once it lives near the clock, one failed action does not end it.
        };
        // The old copy started with Windows, now this one does it.
        var instead = !demo && first && StartupRegistration.OtherCopy();
        if (instead && Services.Install.CanInstall) StartupRegistration.SetEnabled(true);

        // The first state is there at once, without a move and without a hint.
        if (Settings.ProtectAtStart) Protection.Set(true);
        lantern = new LanternState(Protection.State == ProtectionState.On, RayMotion.Current);
        Services.Log(Protection.State);
        Protection.Changed += Follow;

        tray = new TrayIcon((_, _) => { }, Tip());
        tray.Follow(Theme.Flower, lantern);
        tray.MenuAsked += () => { hint?.Leave(); menu!.Toggle(tray.Bounds()); };
        tray.OpenAsked += () => { menu!.Dismiss(); ShowWindow(); };
        Services.Checked += Fill;
        Tell();

        if (Services.Install.TakeResult(updated) is var (version, problem))
            Say(problem == null ? Speech.Of("Физалис обновлён", "Busy Physalis is updated") : Speech.Of("Обновить не удалось", "The update did not work"),
                problem ?? Speech.Of($"Версия {version.Product}, сборка {version.Build}.", $"Version {version.Product}, build {version.Build}."), longer: true);
        else if (Protection.State == ProtectionState.Failed) Say(Phrases.State(Protection.State), Phrases.Hint(Protection.State));
        else if (instead || first && OldRuns) Say(Speech.Of("LockBlock теперь Физалис", "LockBlock is now Busy Physalis"),
            Speech.Of("Всё работает как раньше, запуск вместе с Windows сохранён.", "Everything works as before, the start with Windows is kept."), longer: true);
        else if (first) Say(Speech.Of("Физалис живёт здесь", "Busy Physalis lives here"),
            Speech.Of("Фонарик горит – экран не погаснет. Щёлкните по нему, чтобы открыть меню.", "While the lantern burns, the screen stays on. Click it to open the menu."), longer: true);
        if (demo) ShowWindow();
        _ = Services.CheckQuietly();
    }

    private void Prepare(bool demo, Func<bool> enable, Action disable)
    {
        Speech.Choose(AppSettings.Choice<LanguageChoice>(Settings.Language));
        var pair = BusyGarden.Motion.Data.Colors.Current.Pairs.Any(pair => pair.Id == Settings.Pair) ? Settings.Pair : null;
        Theme = Theme.Attach(this, "physalis", pair, AppSettings.Choice<ThemeChoice>(Settings.Theme));
        Services = new Services(demo);
        Protection = new Protection(enable, disable);
    }

    /// <summary>For pictures: the look and the services, and Windows agrees or not as it is told.</summary>
    internal void Pretend(Func<bool> enable)
    {
        Prepare(true, enable, () => { });
        Protection.Set(true);
        lantern = new LanternState(true, RayMotion.Current);
        Protection.Changed += Follow;
    }

    protected override void OnExit(ExitEventArgs e)
    {
        closing = true;
        window?.Stop();
        power.Dispose();
        tray?.Dispose();
        base.OnExit(e);
    }

    private static string Tip(ProtectionState state) => $"{Phrases.Name}: {char.ToLowerInvariant(Phrases.State(state)[0])}{Phrases.State(state)[1..]}";
    private string Tip() => Tip(Protection.State);

    // Everything that shows the state follows it from here.
    private void Follow()
    {
        var state = Protection.State;
        if (state == ProtectionState.Failed) lantern.Failed(Animations.Now);
        else lantern.Work(state == ProtectionState.On, Animations.Now);
        window?.ShowState();
        Fill();
        if (Still) return;
        Services.Log(state);
        tray?.Update(Tip());
        if (Settings.ShowHint || state == ProtectionState.Failed) Say(Phrases.State(state), Phrases.Hint(state));
    }

    private void Say(string words, string more, bool longer = false) => hint!.Say(words, more, tray!.Bounds(), longer);

    /// <summary>The menu and the hint have their language from the beginning, so another one brings new ones.</summary>
    internal void Tell()
    {
        menu?.CloseForGood();
        hint?.Close();
        menu = new TrayMenu(Phrases.Name) { Unwatched = Still, Sign = new FlowerSign { Width = 30, Height = 30, Stage = lantern } };
        hint = new TrayHint(Phrases.Name) { Sign = new FlowerSign { Stage = lantern } };
        hint.Clicked += ShowWindow;
        tray?.Update(Tip());
        Fill();
    }

    internal TrayMenu? Menu => menu;
    internal TrayHint? Hint => hint;

    private void Fill()
    {
        if (closing || menu == null) return;
        menu.SetState(Phrases.State(Protection.State));
        menu.Items =
        [
            new(Protection.State == ProtectionState.On ? Phrases.Action(ProtectionState.On) : Phrases.Action(ProtectionState.Off), Protection.Toggle) { Icon = "power" },
            new(Speech.Of("Настройки", "Settings"), ShowWindow) { Icon = "settings", Dot = Services.HasUpdate ? Speech.Of("есть новая версия", "there is a new version") : null },
            new(Speech.Of("Выйти", "Exit"), Shutdown) { Separated = true },
        ];
    }

    internal void ShowWindow()
    {
        if (tray == null || closing) return; // A second copy may ask before this one is ready.
        hint?.Leave();
        window ??= Make();
        if (window.IsVisible)
        {
            if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal;
            window.Activate();
            return;
        }
        window.OpenFrom(() => tray?.Bounds() is { } at ? new Rect(at.X, at.Y, at.Width, at.Height) : null);
    }

    /// <summary>For pictures: outside the screen.</summary>
    internal MainWindow Aside(int left)
    {
        window = Make();
        (window.WindowStartupLocation, window.Left, window.Top) = (WindowStartupLocation.Manual, left, 0);
        (window.ShowActivated, window.ShowInTaskbar, window.AppearOnShow) = (false, false, false);
        window.Show();
        return window;
    }

    private MainWindow Make()
    {
        var made = new MainWindow(this) { Icon = IconPicture.ForWindow(LanternPainter.Icon(Theme.Flower, () => LanternPose.Lit)) };
        made.Closed += (closed, _) => { if (window == closed) window = null; }; // Another language brings a new window.
        return made;
    }

    /// <summary>Another language: an open window keeps its own, so it is made anew in the same place.</summary>
    internal void Retell(LanguageChoice choice)
    {
        Speech.Choose(choice);
        Tell();
        var before = window;
        window = Make();
        if (before != null)
        {
            (window.WindowStartupLocation, window.Left, window.Top) = (WindowStartupLocation.Manual, before.Left, before.Top);
            (window.Width, window.Height, window.AppearOnShow) = (before.Width, before.Height, false);
            window.Section = before.Section;
        }
        window.Show();
        before?.CloseForGood();
    }
}
