# LockBlock

Tiny Windows tray utility that prevents idle screen locking and system sleep using the native Windows Power Request API.

LockBlock starts without a main window, immediately enables protection, and stays in the system tray. Use **Prevent idle lock** or double-click the tray icon to toggle protection. Enable **Start with Windows** to register the current executable in the current user's Windows `Run` registry key. Use **Exit** to clear all power requests and close the app.

It uses `PowerCreateRequest` / `PowerSetRequest` and falls back to `SetThreadExecutionState` only if necessary. It does not simulate mouse movement or keyboard input, requires no administrator rights, and has no third-party dependencies.

LockBlock requires the **.NET 10 Desktop Runtime (x64)**. If it is not installed, download `install-dotnet.ps1` from the same GitHub Release and run it, or install the runtime directly from [Microsoft](https://dotnet.microsoft.com/download/dotnet/10.0).

## Run and build

Run `LockBlock.exe` directly. Only one instance can run at a time.

Build with the installed .NET 10 SDK:

```powershell
dotnet build
```

Create a compact framework-dependent single-file Windows x64 executable (or run `publish.bat`):

```powershell
dotnet publish -c Release -r win-x64 --self-contained false -o release
```

The executable is written to:

```text
release\LockBlock.exe
```

The application itself needs no installer or administrator rights. The shared .NET 10 Desktop Runtime must be installed once on the target Windows 10/11 computer; its system-wide installer may request elevation.

The optional startup registration is stored per user at `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` and does not require Task Scheduler or administrator rights. If you move the executable, enable **Start with Windows** again from its new location.

> LockBlock prevents Windows idle behaviour that respects Power Requests. Organization-enforced RDP/VDI session timeout policies may work independently and cannot necessarily be overridden by an application.
