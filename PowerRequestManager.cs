using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;

namespace LockBlock;

internal sealed class PowerRequestManager : IDisposable
{
    private const string Reason = "LockBlock is preventing idle screen locking";
    private static readonly IntPtr InvalidHandleValue = new(-1);

    private IntPtr _requestHandle;
    private bool _displayRequestSet;
    private bool _systemRequestSet;
    private bool _usingFallback;
    private bool _disposed;

    internal bool IsEnabled => _requestHandle != IntPtr.Zero || _usingFallback;

    internal bool Enable()
    {
        ObjectDisposedException.ThrowIf(_disposed, this);
        if (IsEnabled)
        {
            return true;
        }

        try
        {
            if (TryEnablePowerRequest())
            {
                return true;
            }
        }
        catch (Exception ex) when (ex is Win32Exception or DllNotFoundException or EntryPointNotFoundException)
        {
            Debug.WriteLine($"Power Request API failed: {ex.Message}");
            ReleasePowerRequest();
        }

        return TryEnableFallback();
    }

    internal void Disable()
    {
        if (_disposed)
        {
            return;
        }

        ReleasePowerRequest();

        if (_usingFallback)
        {
            NativePowerRequest.SetThreadExecutionState(NativePowerRequest.ExecutionState.Continuous);
            _usingFallback = false;
        }
    }

    private bool TryEnablePowerRequest()
    {
        IntPtr reasonString = Marshal.StringToHGlobalUni(Reason);
        try
        {
            var context = new NativePowerRequest.ReasonContext
            {
                Version = NativePowerRequest.PowerRequestContextVersion,
                Flags = NativePowerRequest.PowerRequestContextSimpleString,
                SimpleReasonString = reasonString
            };

            _requestHandle = NativePowerRequest.PowerCreateRequest(ref context);
        }
        finally
        {
            Marshal.FreeHGlobal(reasonString);
        }

        if (_requestHandle == IntPtr.Zero || _requestHandle == InvalidHandleValue)
        {
            _requestHandle = IntPtr.Zero;
            Debug.WriteLine($"PowerCreateRequest failed: {Marshal.GetLastWin32Error()}");
            return false;
        }

        _displayRequestSet = NativePowerRequest.PowerSetRequest(
            _requestHandle,
            NativePowerRequest.PowerRequestType.DisplayRequired);
        _systemRequestSet = NativePowerRequest.PowerSetRequest(
            _requestHandle,
            NativePowerRequest.PowerRequestType.SystemRequired);

        if (_displayRequestSet && _systemRequestSet)
        {
            return true;
        }

        Debug.WriteLine($"PowerSetRequest failed: {Marshal.GetLastWin32Error()}");
        ReleasePowerRequest();
        return false;
    }

    private bool TryEnableFallback()
    {
        try
        {
            var result = NativePowerRequest.SetThreadExecutionState(
                NativePowerRequest.ExecutionState.Continuous |
                NativePowerRequest.ExecutionState.DisplayRequired |
                NativePowerRequest.ExecutionState.SystemRequired);

            _usingFallback = result != 0;
            if (!_usingFallback)
            {
                Debug.WriteLine($"SetThreadExecutionState failed: {Marshal.GetLastWin32Error()}");
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            Debug.WriteLine($"SetThreadExecutionState unavailable: {ex.Message}");
            _usingFallback = false;
        }

        return _usingFallback;
    }

    private void ReleasePowerRequest()
    {
        if (_requestHandle == IntPtr.Zero)
        {
            return;
        }

        if (_displayRequestSet)
        {
            NativePowerRequest.PowerClearRequest(
                _requestHandle,
                NativePowerRequest.PowerRequestType.DisplayRequired);
        }

        if (_systemRequestSet)
        {
            NativePowerRequest.PowerClearRequest(
                _requestHandle,
                NativePowerRequest.PowerRequestType.SystemRequired);
        }

        NativePowerRequest.CloseHandle(_requestHandle);
        _requestHandle = IntPtr.Zero;
        _displayRequestSet = false;
        _systemRequestSet = false;
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }

        Disable();
        _disposed = true;
    }
}
