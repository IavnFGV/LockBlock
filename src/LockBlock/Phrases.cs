using BusyGarden.Wpf;

namespace LockBlock;

/// <summary>What is said about the state of protection in the window, in the menu and near the clock.</summary>
internal static class Phrases
{
    internal static string Name => Speech.Of("Физалис", "Busy Physalis");

    internal static string State(ProtectionState state) => state switch
    {
        ProtectionState.On => Speech.Of("Экран не погаснет", "The screen stays on"),
        ProtectionState.Off => Speech.Of("Защита выключена", "Protection is off"),
        _ => Speech.Of("Защита не включилась", "Protection did not turn on"),
    };

    internal static string About(ProtectionState state, DateTime since)
    {
        var time = since.ToString(Speech.Of("H:mm", "t"));
        return state switch
        {
            ProtectionState.On => Speech.Of($"Компьютер тоже не заснёт. Включена в {time}.", $"The computer stays awake too. On since {time}."),
            ProtectionState.Off => Speech.Of("Экран погаснет, а компьютер заснёт, как настроено в Windows.", "The screen and the computer go to sleep as set in Windows."),
            _ => Refused,
        };
    }

    internal static string Hint(ProtectionState state) => state switch
    {
        ProtectionState.On => Speech.Of("Компьютер тоже не заснёт", "The computer stays awake too"),
        ProtectionState.Off => Speech.Of("Экран погаснет как обычно", "The screen goes dark as usual"),
        _ => Refused,
    };

    internal static string Action(ProtectionState state) => state switch
    {
        ProtectionState.On => Speech.Of("Выключить защиту", "Turn protection off"),
        ProtectionState.Off => Speech.Of("Включить защиту", "Turn protection on"),
        _ => Speech.Of("Повторить", "Try again"),
    };

    private static string Refused => Speech.Of("Windows не принял запрос. Попробуйте ещё раз.", "Windows did not accept the request. Try again.");
}
