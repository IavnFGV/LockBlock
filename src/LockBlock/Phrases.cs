using BusyGarden.Wpf;

namespace LockBlock;

/// <summary>What is said about the state of protection in the window, in the menu and near the clock.</summary>
internal static class Phrases
{
    internal static string Name => Speech.Text("app.name");

    internal static string State(ProtectionState state) => state switch
    {
        ProtectionState.On => Speech.Text("protection.on"),
        ProtectionState.Off => Speech.Text("protection.off"),
        _ => Speech.Text("protection.failed"),
    };

    internal static string Tip(ProtectionState state) => state switch
    {
        ProtectionState.On => Speech.Text("tray.on", Name),
        ProtectionState.Off => Speech.Text("tray.off", Name),
        _ => Speech.Text("tray.failed", Name),
    };

    internal static string About(ProtectionState state, DateTime since) => state switch
    {
        ProtectionState.On => Speech.Text("protection.on-about", since),
        ProtectionState.Off => Speech.Text("protection.off-about"),
        _ => Speech.Text("protection.failed-more"),
    };

    internal static string Hint(ProtectionState state) => state switch
    {
        ProtectionState.On => Speech.Text("protection.on-hint"),
        ProtectionState.Off => Speech.Text("protection.off-hint"),
        _ => Speech.Text("protection.failed-more"),
    };

    internal static string Action(ProtectionState state) => state switch
    {
        ProtectionState.On => Speech.Text("protection.turn-off"),
        ProtectionState.Off => Speech.Text("protection.turn-on"),
        _ => Speech.Text("protection.repeat"),
    };
}
