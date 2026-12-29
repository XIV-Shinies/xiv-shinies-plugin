using Xunit;
using XIVShinies.SyncPlugin.Sync;

namespace XIVShinies.SyncPlugin.Tests.Sync;

// Sweeps wait for /config while none has arrived. Polls are numbered from 1 as they start.
public class FirstConfigWaitTests
{
    [Fact]
    public void Sweeps_wait_from_the_start()
    {
        Assert.True(new FirstConfigWait().Waiting);
    }

    // A failure ends it too, so the upload can show what is wrong.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void The_first_poll_to_finish_ends_the_wait(bool failed)
    {
        var wait = new FirstConfigWait();

        wait.Finished(pollNumber: 1, failed);

        Assert.False(wait.Waiting);
    }

    // The player may have fixed something since the last answer, so a press asks again.
    [Fact]
    public void Asking_again_holds_sweeps_until_a_new_poll_answers()
    {
        var wait = new FirstConfigWait();
        wait.Finished(1, failed: false);

        wait.Begin(pollsStarted: 1, pressed: true);
        Assert.True(wait.Waiting);

        wait.Finished(2, failed: false);
        Assert.False(wait.Waiting);
    }

    // A refusal already on its way answers for the moment before the fix.
    [Fact]
    public void An_answer_already_on_its_way_does_not_end_the_wait()
    {
        var wait = new FirstConfigWait();

        wait.Begin(pollsStarted: 1, pressed: true);
        wait.Finished(1, failed: false);

        Assert.True(wait.Waiting);
    }

    // FirstConfigWait.Finished says why a failure counts even from a poll already on its way.
    [Fact]
    public void A_failure_already_on_its_way_ends_the_wait()
    {
        var wait = new FirstConfigWait();

        wait.Begin(pollsStarted: 1, pressed: true);
        wait.Finished(1, failed: true);

        Assert.False(wait.Waiting);
    }

    // The old token's poll says nothing about the new one, however it ends.
    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public void A_poll_for_a_replaced_token_does_not_end_the_wait(bool failed)
    {
        var wait = new FirstConfigWait();

        wait.BeginForNewToken(pollsStarted: 1);
        wait.Finished(1, failed);
        Assert.True(wait.Waiting);

        wait.Finished(2, failed);
        Assert.False(wait.Waiting);
    }

    // A press after the token change must not let the old token's poll back in.
    [Fact]
    public void A_press_after_a_new_token_still_ignores_the_old_tokens_poll()
    {
        var wait = new FirstConfigWait();

        wait.BeginForNewToken(pollsStarted: 1);
        wait.Begin(pollsStarted: 1, pressed: true);
        wait.Finished(1, failed: true);

        Assert.True(wait.Waiting);
    }

    // HoldsPress makes the Sync now button show "Syncing", so a login's wait must not count.
    [Fact]
    public void Only_a_press_is_held_as_one()
    {
        var wait = new FirstConfigWait();
        Assert.False(wait.HoldsPress);

        wait.Begin(pollsStarted: 0, pressed: true);
        Assert.True(wait.HoldsPress);

        wait.Finished(1, failed: false);
        Assert.False(wait.HoldsPress);

        wait.Begin(pollsStarted: 1, pressed: false);
        Assert.False(wait.HoldsPress);
    }

    [Fact]
    public void A_new_token_drops_the_held_press()
    {
        var wait = new FirstConfigWait();

        wait.Begin(pollsStarted: 0, pressed: true);
        wait.BeginForNewToken(pollsStarted: 0);

        Assert.False(wait.HoldsPress);
    }
}
