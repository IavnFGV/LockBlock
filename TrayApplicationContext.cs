namespace LockBlock;

internal sealed class TrayApplicationContext : ApplicationContext
{
    private readonly PowerRequestManager _powerRequests = new();
    private readonly Icon _enabledIcon = TrayIconFactory.Create(true);
    private readonly Icon _disabledIcon = TrayIconFactory.Create(false);
    private readonly ToolStripMenuItem _toggleItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly NotifyIcon _notifyIcon;
    private bool _disposed;

    internal TrayApplicationContext()
    {
        _toggleItem = new ToolStripMenuItem("Prevent idle lock")
        {
            CheckOnClick = true
        };
        _toggleItem.Click += (_, _) => SetProtection(_toggleItem.Checked);

        _startupItem = new ToolStripMenuItem("Start with Windows")
        {
            CheckOnClick = true,
            Checked = StartupRegistration.IsEnabled()
        };
        _startupItem.Click += (_, _) =>
        {
            bool requestedState = _startupItem.Checked;
            if (!StartupRegistration.SetEnabled(requestedState))
            {
                _startupItem.Checked = StartupRegistration.IsEnabled();
            }
        };

        var exitItem = new ToolStripMenuItem("Exit");
        exitItem.Click += (_, _) => ExitThread();

        var menu = new ContextMenuStrip();
        menu.Items.Add(_toggleItem);
        menu.Items.Add(_startupItem);
        menu.Items.Add(new ToolStripSeparator());
        menu.Items.Add(exitItem);

        _notifyIcon = new NotifyIcon
        {
            ContextMenuStrip = menu,
            Icon = _disabledIcon,
            Text = "LockBlock — disabled",
            Visible = true
        };
        _notifyIcon.DoubleClick += (_, _) => SetProtection(!_powerRequests.IsEnabled);

        SetProtection(true);
    }

    private void SetProtection(bool enabled)
    {
        bool active = enabled && _powerRequests.Enable();
        if (!enabled)
        {
            _powerRequests.Disable();
        }

        _toggleItem.Checked = active;
        _notifyIcon.Icon = active ? _enabledIcon : _disabledIcon;
        _notifyIcon.Text = active
            ? "LockBlock — idle locking disabled"
            : enabled
                ? "LockBlock — protection error"
                : "LockBlock — disabled";
    }

    protected override void ExitThreadCore()
    {
        DisposeResources();
        base.ExitThreadCore();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            DisposeResources();
        }

        base.Dispose(disposing);
    }

    private void DisposeResources()
    {
        if (_disposed)
        {
            return;
        }

        _disposed = true;
        _notifyIcon.Visible = false;
        _powerRequests.Dispose();
        _notifyIcon.ContextMenuStrip?.Dispose();
        _notifyIcon.Dispose();
        _enabledIcon.Dispose();
        _disabledIcon.Dispose();
    }
}
