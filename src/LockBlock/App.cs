using System.Diagnostics;
using System.Windows;
using System.Windows.Threading;
using BusyGarden.Motion;
using BusyGarden.Support;
using BusyGarden.Wpf;

namespace LockBlock;

/// <summary>The lantern near the clock, its menu and window, and the protection they show.</summary>
/// <param name="stand">Plays Windows and GitHub to repeat a failure.</param>
internal sealed class App(Diary diary, bool demo = false, bool updated = false, OldCopy? old = null, Stand? stand = null) : Application
{
    private readonly PowerRequestManager power = new();
    private LanternState lantern = null!;
    private TrayIcon? tray;
    private TrayMenu? menu;
    private TrayHint? hint;
    private MainWindow? window;
    private bool closing, pretended;
    private long took; // How long Windows thought about the last request, in milliseconds.
    private Action deaf = () => { };

    internal AppSettings Settings { get; private set; } = new();
    internal Protection Protection { get; private set; } = null!;
    internal Services Services { get; private set; } = null!;
    internal Theme Theme { get; private set; } = null!;

    /// <summary>The lanterns of the window, of the menu, of the hint and near the clock show the same.</summary>
    internal ILanternStage Lantern => lantern;
    internal bool Demo => demo;
    private bool Apart => demo || stand != null || Still;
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
        if (!AppSettings.Exist) Settings.Save(); // Also when a broken file was put aside.
        if (stand == null) Prepare(power.Enable, power.Disable);
        else Prepare(stand.Power, () => { });
        SessionEnding += (_, _) => diary.Exit("windows");
        Animations.User = Settings.Animation;
        DispatcherUnhandledException += (_, error) =>
        {
            if (tray == null) return; // It ends here, Crash.Watch writes it down and opens the window of Rescue.
            diary.Failed(error.Exception);
            error.Handled = true; // Once it lives near the clock, one failed action does not end it.
        };
        // The old copy started with Windows, now this one does it.
        var instead = !Apart && first && StartupRegistration.OtherCopy();
        if (instead && Services.Install.CanInstall) WithWindows = true;

        // The first state is there at once, without a move and without a hint.
        if (Settings.ProtectAtStart) Protection.Set(true);
        lantern = new LanternState(Protection.State == ProtectionState.On, RayMotion.Current);
        diary.Changed("place", Place.Now(Theme, Services.Install.CanInstall));
        Chosen();
        Told();
        Protection.Changed += Follow;

        tray = new TrayIcon((_, _) => { }, Phrases.Tip(Protection.State));
        tray.Follow(Theme.Flower, lantern);
        tray.MenuAsked += () => { hint?.Leave(); menu!.Toggle(tray.Bounds()); };
        tray.OpenAsked += () => { menu!.Dismiss(); ShowWindow(); };
        Services.Checked += Fill;
        Tell();
        Speech.Changed += Tell;

        string? failure = null;
        if (Services.Install.TakeResult(updated) is var (version, problem))
        {
            if (problem == null) Say(Speech.Text("hint.updated"), Speech.Text("hint.updated-more", version.Product, version.Build), longer: true);
            failure = problem;
        }
        else if (Protection.State == ProtectionState.Failed) Say(Phrases.State(Protection.State), Phrases.Hint(Protection.State));
        else if (instead || first && OldRuns) Say(Speech.Text("hint.renamed"), Speech.Text("hint.renamed-more"), longer: true);
        else if (first) Say(Speech.Text("hint.first"), Speech.Text("hint.first-more"), longer: true);
        if (failure != null) (window = Make()).UpdateFailed(failure); // The report is one press away, the log of the installer is in it.
        if (demo || failure != null) ShowWindow();
        if (stand != null) Play(stand);
        deaf = Place.Follow(diary);
        diary.Ready();
        Services.Start();
    }

    private void Play(Stand stand)
    {
        if (stand.Window) Aside(-20000);
        if (stand.ToggleS <= 0) return;
        var hand = new DispatcherTimer { Interval = TimeSpan.FromSeconds(stand.ToggleS) };
        hand.Tick += (_, _) => Protection.Toggle();
        hand.Start();
    }

    private void Prepare(Func<bool> enable, Action disable)
    {
        Speech.Load(typeof(App).Assembly);
        Speech.Choose(AppSettings.Choice<LanguageChoice>(Settings.Language));
        var pair = BusyGarden.Motion.Data.Colors.Current.Pairs.Any(pair => pair.Id == Settings.Pair) ? Settings.Pair : null;
        Theme = Theme.Attach(this, "physalis", pair, AppSettings.Choice<ThemeChoice>(Settings.Theme));
        Services = new Services(diary, Apart, () => Settings.CheckUpdates, stand);
        Protection = new Protection(() => Timed(enable), () => Timed(() => { disable(); return true; }));
    }

    /// <summary>For pictures: the look and the services, and Windows agrees or not as it is told.</summary>
    internal void Pretend(Func<bool> enable)
    {
        Prepare(enable, () => { });
        Protection.Set(true);
        lantern = new LanternState(true, RayMotion.Current);
        Protection.Changed += Follow;
        Services.Checked += Fill;
        Tell();
        Speech.Changed += Tell;
    }

    private bool Timed(Func<bool> ask)
    {
        var clock = Stopwatch.StartNew();
        var agreed = ask();
        took = clock.ElapsedMilliseconds;
        return agreed;
    }

    private void Told() => diary.Protection(Protection.State, stand == null ? power.Way : "stand", stand == null ? power.Code : 0, took);

    /// <summary>Saves the settings after a choice and writes down what is chosen now.</summary>
    internal void Keep()
    {
        if (!Settings.Save()) diary.Asked("settings_save", "Refused", 0);
        Chosen();
    }

    /// <summary>What is chosen, every field by its name: another one in the file must not get into a report by itself.</summary>
    private void Chosen() => diary.Changed("state",
        ("protect_at_start", Settings.ProtectAtStart), ("with_windows", WithWindows), ("show_hint", Settings.ShowHint), ("check_updates", Settings.CheckUpdates),
        ("theme", Theme.Choice.ToString()), ("pair", Theme.Pair.Id), ("language", Speech.Choice.ToString()), ("shown_in", Speech.Russian ? "ru" : "en"),
        ("animation", Settings.Animation), ("settings", Settings.Source));

    /// <summary>The start together with Windows. A trial copy does not touch it.</summary>
    internal bool WithWindows
    {
        get => Apart ? pretended : StartupRegistration.IsEnabled();
        set
        {
            if (Apart) { pretended = value; return; }
            var clock = Stopwatch.StartNew();
            diary.Asked("autostart", StartupRegistration.SetEnabled(value) ? null : "Refused", clock.ElapsedMilliseconds, ("on", value));
        }
    }

    /// <summary>All settings as at the first start. What protection does now stays.</summary>
    /// <returns>False when the disk did not take them.</returns>
    internal bool Reset()
    {
        Settings = new() { Source = "reset" };
        var saved = Settings.Save();
        if (WithWindows) WithWindows = false; // The line of another copy is not ours.
        Animations.User = Settings.Animation;
        Theme.Choose(ThemeChoice.System);
        Theme.ChoosePair(Theme.Flower.Pair ?? Theme.Flower.Id);
        Speech.Choose(LanguageChoice.System); // The last: the window reads everything again after it.
        Chosen();
        return saved;
    }

    /// <summary>The cross only hides the window, so here everything is closed for good.</summary>
    internal void End(string why)
    {
        diary.Exit(why);
        closing = true;
        window?.CloseForGood();
        menu?.CloseForGood();
        hint?.Close();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        closing = true;
        deaf();
        window?.Stop();
        Services?.Dispose();
        power.Dispose();
        tray?.Dispose();
        base.OnExit(e);
    }

    // Everything that shows the state follows it from here.
    private void Follow()
    {
        var state = Protection.State;
        if (state == ProtectionState.Failed) lantern.Failed(Animations.Now);
        else lantern.Work(state == ProtectionState.On, Animations.Now);
        window?.ShowState();
        Fill();
        if (Still) return;
        Told();
        tray?.Update(Phrases.Tip(state));
        if (Settings.ShowHint || state == ProtectionState.Failed) Say(Phrases.State(state), Phrases.Hint(state));
    }

    private void Say(string words, string more, bool longer = false) => hint!.Say(words, more, tray!.Bounds(), longer);

    /// <summary>The menu and the hint have their language from the beginning, so another one brings new ones.</summary>
    private void Tell()
    {
        if (closing) return;
        menu?.CloseForGood();
        hint?.Close();
        menu = new TrayMenu(Phrases.Name) { Unwatched = Still, Sign = new FlowerSign { Width = 30, Height = 30, Stage = lantern } };
        hint = new TrayHint(Phrases.Name) { Sign = new FlowerSign { Stage = lantern } };
        hint.Clicked += ShowWindow;
        tray?.Update(Phrases.Tip(Protection.State));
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
            new(Speech.Text("menu.settings"), ShowWindow) { Icon = "settings", Dot = Services.HasUpdate ? Speech.Text("menu.new-version") : null },
            new(Speech.Text("menu.exit"), () => End("person")) { Separated = true },
        ];
    }

    internal void ShowWindow()
    {
        if (tray == null || closing) return; // A second copy may ask before this one is ready.
        hint?.Leave();
        window ??= Make();
        if (window.WindowState == WindowState.Minimized) window.WindowState = WindowState.Normal; // It may also be hidden from there.
        if (window.IsVisible)
        {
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
        var made = new MainWindow(this);
        void Dress() => made.Icon = IconPicture.ForWindow(LanternPainter.Icon(Theme.Flower, () => LanternPose.Lit));
        Dress();
        Theme.IconChanged += Dress; // The window lives as long as the program.
        return made;
    }
}
