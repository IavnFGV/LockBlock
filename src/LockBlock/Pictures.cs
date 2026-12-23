using System.IO;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using BusyGarden.Motion;
using BusyGarden.Wpf;

namespace LockBlock;

/// <summary>--shot: every window in both languages and themes, and app.ico of the program itself. Nothing of the user is in them.</summary>
internal static class Pictures
{
    private const int Outside = -20000;

    internal static int Make(string folder)
    {
        AppFolder.Path = Path.Combine(Path.GetTempPath(), "busy-physalis-pictures");
        Directory.CreateDirectory(folder);
        var app = new App(demo: true, updated: false, old: null) { Still = true };
        var code = 0;
        app.Dispatcher.InvokeAsync(async () =>
        {
            try { await All(app, folder); }
            catch (Exception error) { Console.Error.WriteLine(error); code = 1; }
            app.Dispatcher.InvokeShutdown();
        });
        Dispatcher.Run();
        return code;
    }

    private static async Task All(App app, string folder)
    {
        var agrees = true;
        app.Pretend(() => agrees);
        Animations.User = false;
        WriteIcon(Path.Combine(folder, "app.ico"), app.Theme);
        File.WriteAllBytes(Path.Combine(folder, "flower.png"), Draw(app.Theme, 400));
        foreach (var language in new[] { LanguageChoice.Russian, LanguageChoice.English })
            foreach (var choice in new[] { ThemeChoice.Light, ThemeChoice.Dark })
            {
                Speech.Choose(language);
                app.Theme.Choose(choice);
                app.Protection.Set(true);
                app.Tell();
                var name = (language == LanguageChoice.Russian ? "" : "english-") + (choice == ThemeChoice.Dark ? "dark" : "light");
                var window = app.Aside(Outside);
                foreach (var section in Enumerable.Range(0, window.Count))
                {
                    window.Section = section;
                    await Settle();
                    Save(window, $"section-{section}");
                }
                await Small("on");
                window.Section = 0;
                app.Protection.Set(false);
                await Settle();
                Save(window, "off");
                await Small("off");
                agrees = false;
                app.Protection.Set(true);
                agrees = true;
                await Settle();
                Save(window, "failed");
                window.CloseForGood();

                async Task Small(string state)
                {
                    var menu = app.Menu!;
                    (menu.Left, menu.Top) = (Outside, 0);
                    menu.Show();
                    app.Hint!.Say(Phrases.State(app.Protection.State), Phrases.Hint(app.Protection.State), new System.Drawing.Rectangle(Outside, 0, 24, 24));
                    await Settle();
                    Save(menu, $"menu-{state}");
                    Save(app.Hint, $"hint-{state}");
                    menu.Hide();
                    app.Hint.Leave();
                }

                void Save(Window shown, string what) => Pictures.Save((Visual)VisualTreeHelper.GetChild(shown, 0), new Size(shown.ActualWidth, shown.ActualHeight), Path.Combine(folder, $"{what}-{name}.png"));
            }
    }

    private static async Task Settle()
    {
        await Task.Delay(100);
        await Dispatcher.CurrentDispatcher.InvokeAsync(() => { }, DispatcherPriority.ApplicationIdle);
    }

    private static void Save(Visual visual, Size size, string file)
    {
        const int scale = 2;
        var bitmap = new RenderTargetBitmap((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale), 96 * scale, 96 * scale, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        File.WriteAllBytes(file, Png(bitmap));
    }

    private static byte[] Png(BitmapSource bitmap)
    {
        using var memory = new MemoryStream();
        new PngBitmapEncoder { Frames = { BitmapFrame.Create(bitmap) } }.Save(memory);
        return memory.ToArray();
    }

    /// <summary>Bright colors: they are seen on a light and on a dark taskbar or page.</summary>
    private static byte[] Draw(Theme theme, int size)
    {
        var flower = theme.Flower;
        var colors = new LanternPainter.Colors(Theme.Color(theme.Pair.Icon.First), Theme.Color(theme.Pair.Icon.Second), Theme.Color(flower.HeroColor!.Icon), Colors.White, flower.Lantern!);
        var visual = new DrawingVisual();
        var box = new Rect(0, 0, size, size);
        if (size >= 30) box.Inflate(size * .07, size * .07); // A large sign keeps a place for the fallen berry, here it is not needed.
        using (var canvas = visual.RenderOpen()) new LanternPainter().Sign(canvas, box, Lantern.Of(flower)!, new(LanternPose.Lit), colors);
        var bitmap = new RenderTargetBitmap(size, size, 96, 96, PixelFormats.Pbgra32);
        bitmap.Render(visual);
        return Png(bitmap);
    }

    private static void WriteIcon(string file, Theme theme)
    {
        int[] sizes = [16, 20, 24, 32, 40, 48, 64, 256];
        var pictures = sizes.Select(size => Draw(theme, size)).ToArray();
        using var writer = new BinaryWriter(File.Create(file));
        writer.Write((short)0); writer.Write((short)1); writer.Write((short)sizes.Length);
        var offset = 6 + 16 * sizes.Length;
        for (var i = 0; i < sizes.Length; i++)
        {
            writer.Write((byte)sizes[i]); writer.Write((byte)sizes[i]); writer.Write((short)0); // 256 is written as 0.
            writer.Write((short)1); writer.Write((short)32); writer.Write(pictures[i].Length); writer.Write(offset);
            offset += pictures[i].Length;
        }
        foreach (var picture in pictures) writer.Write(picture);
    }
}
