namespace XIVShinies.SyncPlugin.Sync;

/// <summary>
/// Whether sweeps still wait for <c>/config</c> to answer while no config has arrived.
/// </summary>
/// <remarks>
/// A sweep without a config skips every collection the server's manifests drive, so each start of the
/// wait asks for one first. Only an answer to a poll that started after the wait ends it, because one
/// already on its way answers for the moment before; polls are numbered from 1 as they start (see
/// <c>SyncManager</c>). A failure of any poll for the current token ends it too, so an upload can go
/// out and show what is wrong.
/// </remarks>
public sealed class FirstConfigWait
{
    /// <summary>
    /// Guards every field below: the framework thread begins, the poll task finishes, the window reads.
    /// </summary>
    private readonly object gate = new();

    private bool waiting = true;

    /// <summary>Whether a "Sync now" press began the current wait.</summary>
    private bool pressed;

    /// <summary>How many polls had started when the wait began.</summary>
    private int pollsStartedAtWait;

    /// <summary>How many polls had started when the current token was saved.</summary>
    private int pollsStartedAtToken;

    /// <summary>
    /// True until the wait ends. That can be after a config arrives, so a caller also checks for one.
    /// </summary>
    public bool Waiting
    {
        get
        {
            lock (gate)
                return waiting;
        }
    }

    /// <summary>
    /// True until a wait that a "Sync now" press began ends, or another wait replaces it.
    /// </summary>
    public bool HoldsPress
    {
        get
        {
            lock (gate)
                return waiting && pressed;
        }
    }

    /// <summary>Starts the wait again, for a login or a "Sync now" press.</summary>
    /// <param name="pollsStarted">How many <c>/config</c> polls have started so far.</param>
    /// <param name="pressed">Whether a press began it.</param>
    public void Begin(int pollsStarted, bool pressed)
    {
        lock (gate)
        {
            waiting = true;
            this.pressed = pressed;
            pollsStartedAtWait = pollsStarted;
        }
    }

    /// <summary>
    /// Starts the wait again for a new token, which no poll that has already started can end.
    /// </summary>
    /// <param name="pollsStarted">How many <c>/config</c> polls have started so far.</param>
    public void BeginForNewToken(int pollsStarted)
    {
        lock (gate)
        {
            pollsStartedAtToken = pollsStarted;
            Begin(pollsStarted, pressed: false);
        }
    }

    /// <summary>Records that a poll finished, which may end the wait.</summary>
    /// <param name="pollNumber">The finished poll's number.</param>
    /// <param name="failed">
    /// Whether it brought neither a config nor a refusal only the user can fix.
    /// </param>
    public void Finished(int pollNumber, bool failed)
    {
        lock (gate)
        {
            // Any failure for the current token counts: holding out for a later poll would only keep the
            // upload back through a second timeout while the website hangs.
            if (pollNumber > (failed ? pollsStartedAtToken : pollsStartedAtWait))
                waiting = false;
        }
    }
}
