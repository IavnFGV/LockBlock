using System.Diagnostics;

namespace LockBlock;

internal static class Program
{
    private const string MutexName = "Local\\LockBlock.SingleInstance";

    [STAThread]
    private static void Main()
    {
        using var singleInstance = new Mutex(true, MutexName, out bool isFirstInstance);
        if (!isFirstInstance)
        {
            return;
        }

        try
        {
            Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
            Application.ThreadException += (_, args) =>
                Debug.WriteLine($"Unhandled UI exception: {args.Exception}");

            ApplicationConfiguration.Initialize();
            Application.Run(new TrayApplicationContext());
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"LockBlock startup failure: {ex}");
        }
    }
}
