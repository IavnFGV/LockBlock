using System.Windows;
using BusyGarden.Motion;
using BusyGarden.Wpf;
using BusyGarden.Wpf.Pages;

namespace LockBlock;

/// <summary>
/// The window after a failure, or when the first copy does not answer. Nothing of the program itself is loaded:
/// no settings, no icon near the clock, and Windows is not asked to keep the screen on.
/// </summary>
internal static class Rescue
{
    internal static int Run(bool demo, bool hung, EventWaitHandle leave)
    {
        var app = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        app.Startup += (_, _) =>
        {
            Speech.Load(typeof(Rescue).Assembly);
            Theme.Attach(app, "physalis");
            var window = Make(new Services(demo, () => false), hung);
            window.Closed += (_, _) => app.Shutdown();
            window.Show();
        };
        var left = ThreadPool.RegisterWaitForSingleObject(leave, (_, _) => app.Dispatcher.BeginInvoke(() => app.Shutdown()), null, Timeout.Infinite, true);
        try { return app.Run(); }
        finally { left.Unregister(null); }
    }

    internal static RescueWindow Make(Services services, bool hung)
    {
        var flower = Theme.Current!.Flower;
        var window = new RescueWindow(Phrases.Name,
            new UpdateSource(services.App, services.Checker) { Download = services.Download, Install = services.Install, Installing = Unfolding.Movie() },
            services.Feedback, Speech.Text("feedback.journal"), hung: hung)
        {
            Icon = IconPicture.ForWindow(LanternPainter.Icon(flower, () => hung ? LanternPose.Lit : LanternPose.Out)),
        };
        // A burning lantern promises that the screen stays on. After a failure nobody keeps it.
        if (!hung) window.Sign = new FlowerSign { Stage = new LanternState(false, RayMotion.Current) };
        return window;
    }
}
