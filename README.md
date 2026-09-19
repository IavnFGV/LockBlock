# LockBlock

Tiny Windows tray utility that prevents idle screen locking and system sleep using the native Windows Power Request API.

LockBlock starts without a main window, immediately enables protection, and stays in the system tray. Use **Prevent idle lock** or double-click the tray icon to toggle protection. Enable **Start with Windows** to register the current executable in the current user's Windows `Run` registry key. Use **Exit** to clear all power requests and close the app.

It uses `PowerCreateRequest` / `PowerSetRequest` and falls back to `SetThreadExecutionState` only if necessary. It does not simulate mouse movement or keyboard input, requires no administrator rights, and has no third-party dependencies.

## Run and build

Run `LockBlock.exe` directly. Only one instance can run at a time.

Build with the installed .NET 8 SDK:

```powershell
dotnet build
```

Create a self-contained single-file Windows x64 executable (or run `publish.bat`):

```powershell
dotnet publish -c Release -r win-x64 --self-contained true
```

The standalone executable is written to:

```text
bin\Release\net8.0-windows\win-x64\publish\LockBlock.exe
```

No .NET installation, installer, or administrator rights are needed on the target Windows 10/11 computer.

The optional startup registration is stored per user at `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` and does not require Task Scheduler or administrator rights. If you move the executable, enable **Start with Windows** again from its new location.

> LockBlock prevents Windows idle behaviour that respects Power Requests. Organization-enforced RDP/VDI session timeout policies may work independently and cannot necessarily be overridden by an application.
