using System;
using System.Text.Json;
using System.Text.Json.Nodes;
using Xunit;
using XIVShinies.SyncPlugin.Api;
using XIVShinies.SyncPlugin.Beastmaster.Crucible;

namespace XIVShinies.SyncPlugin.Tests.Crucible;

// Which familiar a feed window's pick names, and the closing snapshots that carry it.
public class CrucibleFeedPickTests
{
    // The yes/no prompt's own button numbers.
    private const int Yes = 0;
    private const int No = 1;

    // Two prompts' places in memory, which tell one from the other.
    private const nint Prompt = 0x1000;
    private const nint OtherPrompt = 0x2000;

    /// <summary>A moment in milliseconds, for clicks and prompts that follow at once.</summary>
    private const long Now = 50_000;

    private static readonly DateTimeOffset ObservedAt = new(2026, 11, 22, 12, 0, 0, TimeSpan.Zero);

    // A click on a familiar the window marks as unable to eat, such as one that is Down, opens no
    // prompt, so a prompt opening later is another one.
    [Theory]
    [InlineData(1_001)]
    [InlineData(5_000)]
    public void A_prompt_opening_over_a_second_after_a_click_is_not_that_click_s_prompt(long delayMs)
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now + delayMs);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    // A pick's prompt opens within milliseconds of its click; a second leaves room to spare.
    [Theory]
    [InlineData(5)]
    [InlineData(1_000)]
    public void A_prompt_opening_within_a_second_of_a_click_is_that_click_s_prompt(long delayMs)
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now + delayMs);
        pick.Answered(Prompt, Yes);

        Assert.Equal(1, pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_yes_on_the_prompt_a_click_opened_confirms_its_row()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(2, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Equal(2, pick.TakeConfirmedRow());
    }

    // A cancel press closes the prompt with no answer.
    [Fact]
    public void A_prompt_closed_unanswered_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.PromptClosed(Prompt);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_no_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, No);
        pick.PromptClosed(Prompt);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void After_a_no_a_new_click_answered_yes_confirms_the_new_row()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, No);
        pick.PromptClosed(Prompt);
        pick.Clicked(2, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Equal(2, pick.TakeConfirmedRow());
    }

    [Fact]
    public void After_an_unanswered_prompt_a_new_click_answered_yes_confirms_the_new_row()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.PromptClosed(Prompt);
        pick.Clicked(2, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Equal(2, pick.TakeConfirmedRow());
    }

    // Only a click opens a pick's prompt, so a later prompt with no new click is another one.
    [Fact]
    public void A_yes_on_another_prompt_after_a_no_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, No);
        pick.PromptClosed(Prompt);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_yes_on_another_prompt_after_an_unanswered_one_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.PromptClosed(Prompt);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_yes_on_a_prompt_opened_before_any_click_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    // The prompt asks about the row clicked before it opened.
    [Fact]
    public void A_click_while_the_prompt_is_open_leaves_the_prompt_on_its_own_row()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(0, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Clicked(2, Now);
        pick.Answered(Prompt, Yes);

        Assert.Equal(0, pick.TakeConfirmedRow());
    }

    [Fact]
    public void An_answer_with_no_prompt_open_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_button_that_is_neither_yes_nor_no_leaves_the_prompt_waiting()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, 2);
        pick.Answered(Prompt, Yes);

        Assert.Equal(1, pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_yes_after_a_click_whose_row_could_not_be_read_confirms_no_row()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(null, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_yes_after_the_prompt_closed_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.PromptClosed(Prompt);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_no_on_a_later_pick_forgets_an_earlier_yes()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);
        pick.Clicked(2, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, No);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_later_pick_left_unanswered_forgets_an_earlier_yes()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);
        pick.Clicked(2, Now);
        pick.PromptOpened(Prompt, Now);
        pick.PromptClosed(Prompt);

        Assert.Null(pick.TakeConfirmedRow());
    }

    // The game refused this Yes, as for a familiar that is not hungry (see PromptClosed).
    [Fact]
    public void A_yes_whose_prompt_closes_before_the_row_is_taken_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);
        pick.PromptClosed(Prompt);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void After_a_refused_yes_a_new_click_answered_yes_confirms_the_new_row()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);
        pick.PromptClosed(Prompt);
        pick.Clicked(2, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Equal(2, pick.TakeConfirmedRow());
    }

    [Fact]
    public void Another_prompt_closing_leaves_a_confirmed_row()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.PromptOpened(OtherPrompt, Now);
        pick.Answered(Prompt, Yes);
        pick.PromptClosed(OtherPrompt);

        Assert.Equal(1, pick.TakeConfirmedRow());
    }

    // A prompt drops only the row its own Yes confirmed, even when it closes after that row was taken.
    [Fact]
    public void A_prompt_closing_after_its_row_was_taken_leaves_a_later_pick()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);
        pick.TakeConfirmedRow();
        pick.Clicked(2, Now);
        pick.PromptOpened(OtherPrompt, Now);
        pick.Answered(OtherPrompt, Yes);
        pick.PromptClosed(Prompt);

        Assert.Equal(2, pick.TakeConfirmedRow());
    }

    // A prompt from something else, such as an invite, can be open at the same time.
    [Fact]
    public void A_yes_on_another_open_prompt_confirms_nothing()
    {
        var pick = new CrucibleFeedPick();

        pick.PromptOpened(OtherPrompt, Now);
        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(OtherPrompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void Another_prompt_leaves_the_pick_s_own_prompt_waiting()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.PromptOpened(OtherPrompt, Now);
        pick.Answered(OtherPrompt, No);
        pick.PromptClosed(OtherPrompt);
        pick.Answered(Prompt, Yes);

        Assert.Equal(1, pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_click_before_the_row_was_taken_does_not_reach_a_later_prompt()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.TakeConfirmedRow();
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_prompt_open_when_the_row_was_taken_confirms_nothing_later()
    {
        var pick = new CrucibleFeedPick();

        pick.Clicked(1, Now);
        pick.PromptOpened(Prompt, Now);
        pick.TakeConfirmedRow();
        pick.Answered(Prompt, Yes);

        Assert.Null(pick.TakeConfirmedRow());
    }

    // A window can close through two events, and only the first may carry the pick.
    [Fact]
    public void Taking_the_confirmed_row_forgets_it()
    {
        var pick = new CrucibleFeedPick();
        pick.Clicked(0, Now);
        pick.PromptOpened(Prompt, Now);
        pick.Answered(Prompt, Yes);

        pick.TakeConfirmedRow();

        Assert.Null(pick.TakeConfirmedRow());
    }

    [Fact]
    public void A_closed_feed_snapshot_names_the_familiar_in_the_confirmed_row()
    {
        AssertJson(
            """
            {"kind":"team","observedAtUtc":"2026-11-22T12:00:00Z","closed":true,"mode":3,"itemId":148,
             "familiars":[
               {"petId":10,"place":3,"hp":{"current":400,"max":400},"rank":4,"rankSynced":false,
                "feedItemIds":[],"resting":false},
               {"petId":44,"place":3,"hp":{"current":400,"max":400},"rank":4,"rankSynced":false,
                "feedItemIds":[],"resting":false},
               {"petId":16,"place":3,"hp":{"current":400,"max":400},"rank":4,"rankSynced":false,
                "feedItemIds":[],"resting":false}],
             "pickedPetId":44}
            """,
            CrucibleFeedPick.ApplyTo(FeedSnapshot(closed: true), confirmedRow: 1));
    }

    // The key is the plugin's statement that it reads picks, so a cancel still sends it.
    [Fact]
    public void A_closed_feed_snapshot_with_no_confirmed_pick_sends_an_explicit_null()
    {
        var closing = CrucibleUploadBuilder.Team(
            new CrucibleTeamReading(CrucibleTeamMode.Feed, 148, [Familiar(10)]), ObservedAt, closed: true);

        AssertJson(
            """
            {"kind":"team","observedAtUtc":"2026-11-22T12:00:00Z","closed":true,"mode":3,"itemId":148,
             "familiars":[{"petId":10,"place":3,"hp":{"current":400,"max":400},"rank":4,
                           "rankSynced":false,"feedItemIds":[],"resting":false}],
             "pickedPetId":null}
            """,
            CrucibleFeedPick.ApplyTo(closing, confirmedRow: null));
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(3)]
    public void A_row_the_window_does_not_list_sends_an_explicit_null(int row)
    {
        var json = Serialize(CrucibleFeedPick.ApplyTo(FeedSnapshot(closed: true), row));

        Assert.True(json.ContainsKey("pickedPetId"));
        Assert.Null(json["pickedPetId"]);
    }

    // Only a closed feed snapshot carries the key; the server refuses a familiar on any other.
    [Fact]
    public void An_open_feed_snapshot_sends_no_pick_key()
    {
        var json = Serialize(CrucibleFeedPick.ApplyTo(FeedSnapshot(closed: false), confirmedRow: 1));

        Assert.False(json.ContainsKey("pickedPetId"));
    }

    // A campsite's rest also takes a row click and a Yes on a prompt, but is no feed.
    [Theory]
    [InlineData(CrucibleTeamMode.RosterPick)]
    [InlineData(CrucibleTeamMode.Browse)]
    [InlineData(CrucibleTeamMode.Lineup)]
    [InlineData(CrucibleTeamMode.Campsite)]
    [InlineData(CrucibleTeamMode.BlessedHorn)]
    public void A_closed_snapshot_in_any_other_mode_sends_no_pick_key(CrucibleTeamMode mode)
    {
        var closing = CrucibleUploadBuilder.Team(
            new CrucibleTeamReading(mode, null, [Familiar(10)]), ObservedAt, closed: true);

        var json = Serialize(CrucibleFeedPick.ApplyTo(closing, confirmedRow: 0));

        Assert.False(json.ContainsKey("pickedPetId"));
    }

    [Fact]
    public void A_snapshot_of_another_window_is_unchanged()
    {
        var board = CrucibleUploadBuilder.Board(
            new CrucibleBoardReading(CrucibleBoardView.WholeBoard, [], null, null), ObservedAt, true);

        Assert.Same(board, CrucibleFeedPick.ApplyTo(board, confirmedRow: 0));
    }

    /// <summary>A feed window listing Wespe, Damselfly and Mantis, in that order.</summary>
    private static CrucibleObservation FeedSnapshot(bool closed) =>
        CrucibleUploadBuilder.Team(
            new CrucibleTeamReading(CrucibleTeamMode.Feed, 148, [Familiar(10), Familiar(44), Familiar(16)]),
            ObservedAt,
            closed);

    private static CrucibleFamiliar Familiar(uint petId) =>
        new(petId, 3, 400, 400, 4, false, [], false);

    // Serialized as the base type, which is how the request's list writes each snapshot.
    private static JsonObject Serialize(CrucibleObservation observation) =>
        JsonNode.Parse(JsonSerializer.Serialize(observation, ApiJson.Options))!.AsObject();

    /// <summary>Asserts that a snapshot serializes to exactly this JSON object, key for key.</summary>
    private static void AssertJson(string expected, CrucibleObservation observation)
    {
        var actual = Serialize(observation);

        Assert.True(
            JsonNode.DeepEquals(JsonNode.Parse(expected), actual),
            $"Expected {JsonNode.Parse(expected)!.ToJsonString()}\nActual   {actual.ToJsonString()}");
    }
}
