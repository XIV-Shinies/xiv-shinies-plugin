using XIVShinies.SyncPlugin.Api;

namespace XIVShinies.SyncPlugin.Beastmaster.Crucible;

/// <summary>
/// Follows the team window's list clicks and the yes/no prompts opened while it is open, to name the
/// row the player picked and confirmed.
/// </summary>
/// <remarks>
/// In a feed window, a click on a familiar that can eat opens a prompt asking to confirm it, within
/// milliseconds; that prompt asks about the row clicked just before it opened. Only its answer counts,
/// since any other prompt belongs to something else and may be open at the same time. A No, or a prompt
/// closed unanswered, leaves the window open for another click.
/// </remarks>
public sealed class CrucibleFeedPick
{
    // The prompt's button numbers.
    private const int YesButton = 0;
    private const int NoButton = 1;

    /// <summary>The longest a pick's prompt may take to open after its click, with room to spare.</summary>
    private const long PromptDelayMs = 1000;

    /// <summary>The last row clicked, or null when its row could not be read.</summary>
    private int? lastRow;

    /// <summary>When the last row was clicked, in milliseconds.</summary>
    private long clickedAtMs;

    /// <summary>True from a click until the next prompt opens or the row is taken.</summary>
    private bool clickWaiting;

    /// <summary>The open, unanswered prompt a click raised, by its place in memory, or null.</summary>
    private nint? waitingPrompt;

    /// <summary>The row the waiting prompt asks about.</summary>
    private int? promptRow;

    /// <summary>The row the player confirmed, or null.</summary>
    private int? confirmedRow;

    /// <summary>
    /// The player clicked a row of the window's list; null when its row could not be read. A new click
    /// starts a new pick, so it forgets a row already confirmed.
    /// </summary>
    /// <param name="atMs">The moment of the click, on the clock <see cref="PromptOpened"/> is given.</param>
    public void Clicked(int? row, long atMs)
    {
        lastRow = row;
        clickedAtMs = atMs;
        clickWaiting = true;
        confirmedRow = null;
    }

    /// <summary>A yes/no prompt opened while the team window was open.</summary>
    /// <param name="prompt">The prompt's place in memory, which tells it from any other open one.</param>
    /// <param name="atMs">The moment it opened, on the clock <see cref="Clicked"/> is given.</param>
    public void PromptOpened(nint prompt, long atMs)
    {
        if (clickWaiting && atMs - clickedAtMs <= PromptDelayMs)
        {
            waitingPrompt = prompt;
            promptRow = lastRow;
        }

        clickWaiting = false;
    }

    /// <summary>The player pressed a button on a prompt, by its number.</summary>
    /// <remarks>A button that is neither Yes nor No leaves the prompt waiting.</remarks>
    public void Answered(nint prompt, int button)
    {
        if (waitingPrompt != prompt || button is not (YesButton or NoButton))
            return;

        confirmedRow = button == YesButton ? promptRow : null;
        waitingPrompt = null;
    }

    /// <summary>A prompt closed, answered or not.</summary>
    public void PromptClosed(nint prompt)
    {
        if (waitingPrompt == prompt)
            waitingPrompt = null;
    }

    /// <summary>Returns the confirmed row, or null, and forgets every click and answer.</summary>
    public int? TakeConfirmedRow()
    {
        var row = confirmedRow;
        lastRow = null;
        clickWaiting = false;
        waitingPrompt = null;
        promptRow = null;
        confirmedRow = null;
        return row;
    }

    /// <summary>
    /// Puts a pick on a feed window's closing snapshot, as the familiar in that row; any other snapshot
    /// comes back unchanged.
    /// </summary>
    /// <remarks>
    /// The key tells the server the plugin reads picks, so with no confirmed row, or a row the window does
    /// not list, it goes as an explicit null. The rows are the window's familiars in its order, since
    /// <see cref="CrucibleTeam.Read"/> refuses a feed window with an empty place among them.
    /// </remarks>
    public static CrucibleObservation ApplyTo(CrucibleObservation closing, int? confirmedRow)
    {
        if (closing is not CrucibleTeamObservation { Closed: true, Mode: (int)CrucibleTeamMode.Feed } team)
            return closing;

        uint? petId = confirmedRow is { } row && row >= 0 && row < team.Familiars.Count
            ? team.Familiars[row].PetId
            : null;

        return team with { PickedPetId = new CruciblePickedPet(petId) };
    }
}
