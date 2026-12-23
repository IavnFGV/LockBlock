namespace LockBlock;

internal enum ProtectionState { Off, On, Failed }

/// <summary>Whether the screen is kept on. Windows is asked through the two functions; true means it has agreed.</summary>
internal sealed class Protection(Func<bool> enable, Action disable)
{
    internal ProtectionState State { get; private set; }

    /// <summary>When it was turned on.</summary>
    internal DateTime Since { get; private set; }

    /// <summary>Also when the state is the same: a second refusal is an answer too.</summary>
    internal event Action? Changed;

    internal void Set(bool on)
    {
        if (on && State == ProtectionState.On || !on && State == ProtectionState.Off) return;
        if (!on)
        {
            disable();
            State = ProtectionState.Off;
        }
        else if (enable()) (State, Since) = (ProtectionState.On, DateTime.Now);
        else State = ProtectionState.Failed;
        Changed?.Invoke();
    }

    internal void Toggle() => Set(State != ProtectionState.On);
}
