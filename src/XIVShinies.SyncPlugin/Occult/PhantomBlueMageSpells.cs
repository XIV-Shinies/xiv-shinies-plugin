namespace XIVShinies.SyncPlugin.Occult;

/// <summary>Picks out of the game's <c>Action</c> sheet the spells a Phantom Blue Mage learns.</summary>
/// <remarks>
/// Matched by their columns rather than by id, so a spell a patch adds needs no plugin release.
/// </remarks>
public static class PhantomBlueMageSpells
{
    /// <summary>The job of a row that belongs to none: -1 in the sheet, read as an unsigned id.</summary>
    private const uint NoJob = uint.MaxValue;

    /// <summary>The <c>ClassJobCategory</c> row id every one of the spells carries.</summary>
    /// <remarks>
    /// The other phantom jobs' actions carry it too, and only their missing unlock link tells them apart.
    /// Check again after a patch that adds phantom actions: one with a link would be sent as a spell.
    /// </remarks>
    private const uint SpellJobCategory = 142;

    /// <summary>True when an <c>Action</c> row with these values is a spell the player learns.</summary>
    /// <remarks>
    /// The starting spell, Occult Aero, and the copies enemies cast have no unlock link, so the game keeps
    /// no record of learning them and always answers that they are not unlocked.
    /// </remarks>
    /// <param name="jobId">The row's <c>ClassJob</c> id.</param>
    /// <param name="jobCategoryId">The row's <c>ClassJobCategory</c> id.</param>
    /// <param name="unlockLink">The row's <c>UnlockLink</c>, or 0 when it has none.</param>
    public static bool IsLearnable(uint jobId, uint jobCategoryId, uint unlockLink) =>
        jobId == NoJob && jobCategoryId == SpellJobCategory && unlockLink != 0;
}
