using System.Runtime.InteropServices;

namespace LockBlock;

internal static class NativePowerRequest
{
    internal const uint PowerRequestContextVersion = 0;
    internal const uint PowerRequestContextSimpleString = 0x1;

    [Flags]
    internal enum ExecutionState : uint
    {
        SystemRequired = 0x00000001,
        DisplayRequired = 0x00000002,
        Continuous = 0x80000000
    }

    internal enum PowerRequestType
    {
        DisplayRequired = 0,
        SystemRequired = 1
    }

    [StructLayout(LayoutKind.Sequential)]
    internal struct ReasonContext
    {
        internal uint Version;
        internal uint Flags;
        internal IntPtr SimpleReasonString;
    }

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern IntPtr PowerCreateRequest(ref ReasonContext context);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PowerSetRequest(
        IntPtr powerRequest,
        PowerRequestType requestType);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool PowerClearRequest(
        IntPtr powerRequest,
        PowerRequestType requestType);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    internal static extern bool CloseHandle(IntPtr handle);

    [DllImport("kernel32.dll", SetLastError = true)]
    internal static extern ExecutionState SetThreadExecutionState(ExecutionState executionState);
}
