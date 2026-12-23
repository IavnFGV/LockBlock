namespace LockBlock;

/// <summary>
/// LockBlock 1.x near the clock: it keeps the screen on by itself, whatever is chosen here. Its mutex tells whether it runs.
/// While this program holds the mutex, the old one does not start.
/// </summary>
internal sealed class OldCopy(string name = @"Local\LockBlock.SingleInstance") : IDisposable
{
    private readonly Mutex mutex = new(false, name);
    private bool ours;

    /// <summary>Ask from one thread: a mutex belongs to it.</summary>
    internal bool Runs
    {
        get
        {
            try { ours = ours || mutex.WaitOne(0); }
            catch (AbandonedMutexException) { ours = true; } // It was stopped and the mutex has passed to us.
            return !ours;
        }
    }

    public void Dispose()
    {
        if (ours) mutex.ReleaseMutex();
        mutex.Dispose();
    }
}
