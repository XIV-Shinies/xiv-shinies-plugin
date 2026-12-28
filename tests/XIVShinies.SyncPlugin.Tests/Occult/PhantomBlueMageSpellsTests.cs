using Xunit;
using XIVShinies.SyncPlugin.Occult;

namespace XIVShinies.SyncPlugin.Tests.Occult;

// Which Action rows are spells a Phantom Blue Mage can learn. Values are the game's own unless noted.
public class PhantomBlueMageSpellsTests
{
    /// <summary>The job column of a row that belongs to no job: -1 in the sheet, read as unsigned.</summary>
    private const uint NoJob = uint.MaxValue;

    [Theory]
    [InlineData(601)] // Occult Missile
    [InlineData(598)] // Occult Aqua Breath
    [InlineData(599)] // Occult Mighty Guard
    [InlineData(596)] // Occult Aero II
    [InlineData(600)] // Occult White Wind
    [InlineData(597)] // Occult Aero III
    public void A_spell_the_player_learns_is_learnable(uint unlockLink)
    {
        Assert.True(PhantomBlueMageSpells.IsLearnable(NoJob, 142, unlockLink));
    }

    // Occult Aero: the game keeps no unlock for the spell every Phantom Blue Mage starts with.
    [Fact]
    public void The_starting_spell_is_not_learnable()
    {
        Assert.False(PhantomBlueMageSpells.IsLearnable(NoJob, 142, unlockLink: 0));
    }

    // The copy of a spell an enemy casts shares its name, but no job category and no unlock.
    [Fact]
    public void An_enemy_s_copy_of_a_spell_is_not_learnable()
    {
        Assert.False(PhantomBlueMageSpells.IsLearnable(NoJob, 0, unlockLink: 0));
    }

    // Other actions that belong to no job have an unlock too, under other job categories.
    [Theory]
    [InlineData(28, 68165)] // Wyrmwave
    [InlineData(29, 68463)] // Fey Union
    [InlineData(202, 67631)] // Collector's Stellar Standard
    public void An_unlockable_action_of_another_category_is_not_learnable(
        uint jobCategory, uint unlockLink)
    {
        Assert.False(PhantomBlueMageSpells.IsLearnable(NoJob, jobCategory, unlockLink));
    }

    // Made-up values that differ from Occult Missile's only in the job.
    [Fact]
    public void A_job_s_own_action_is_not_learnable()
    {
        Assert.False(PhantomBlueMageSpells.IsLearnable(jobId: 36, 142, 601));
    }
}
