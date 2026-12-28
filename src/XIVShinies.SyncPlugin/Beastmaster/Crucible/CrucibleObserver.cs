using System;
using Dalamud.Game.Addon.Lifecycle;
using Dalamud.Game.Addon.Lifecycle.AddonArgTypes;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Plugin.Services;
using FFXIVClientStructs.FFXIV.Component.GUI;
using XIVShinies.SyncPlugin.Diagnostics;

namespace XIVShinies.SyncPlugin.Beastmaster.Crucible;

/// <summary>
/// Reads the Crucible's windows as the game draws and closes them, follows the team window's feed
/// picks, and reports each reading and close. Every call arrives on the game's main thread.
/// </summary>
/// <remarks>
/// Purely passive: it opens, navigates and clicks nothing, and reads a window only when the game draws
/// it, when it closes, or when the caller asks for one already open, never while the sharing is off or
/// during a fight. Only what a window's reader names is looked at, plus a team-window click's row and a
/// yes/no prompt's button number, and the board's enemy rows are skipped by their type. A window's
/// values are still whole as it closes, so it is read once more and that reading goes with the close
/// (see <see cref="CrucibleFeed.Close"/>).
/// </remarks>
// Window values are raw pointers into game memory, so every access is guarded by hand.
internal sealed unsafe class CrucibleObserver : IDisposable
{
    /// <summary>The game's yes/no prompt, which the team window raises to confirm a feed or a rest.</summary>
    /// <remarks>
    /// Invites and trades use it too and can name another player, so only the button pressed is read.
    /// </remarks>
    private const string Prompt = "SelectYesno";

    private readonly IAddonLifecycle addonLifecycle;
    private readonly IGameGui gameGui;
    private readonly ICondition condition;
    private readonly Func<bool> isSharing;
    private readonly Action<string, CrucibleSnapshot> onRead;
    private readonly Action<string, CrucibleSnapshot?, int?> onClosed;
    private readonly CrucibleNames names;
    private readonly IPluginLog log;

    /// <summary>
    /// Follows the team window's row clicks and the yes/no prompt's answers, since the feed window's
    /// values do not change when a familiar is picked.
    /// </summary>
    private readonly CrucibleFeedPick feedPick = new();

    /// <summary>
    /// Which failures have been logged in full. Open windows keep redrawing, so a repeating fault would
    /// otherwise be logged on every redraw.
    /// </summary>
    private readonly RepeatedFailures readFailures = new();

    /// <summary>Wires the listeners, and reads nothing yet.</summary>
    /// <param name="isSharing">Answers whether the sharing may read right now.</param>
    /// <param name="onRead">Takes each reading, with the name of the window it came from.</param>
    /// <param name="onClosed">
    /// Takes the name of each window that closed, with the window as read at the close, or null when
    /// it could not be read then, and the row a team window's pick confirmed, or null.
    /// </param>
    /// <param name="names">Resolves the results screen's drawn names to ids.</param>
    public CrucibleObserver(
        IAddonLifecycle addonLifecycle,
        IGameGui gameGui,
        ICondition condition,
        Func<bool> isSharing,
        Action<string, CrucibleSnapshot> onRead,
        Action<string, CrucibleSnapshot?, int?> onClosed,
        CrucibleNames names,
        IPluginLog log)
    {
        this.addonLifecycle = addonLifecycle;
        this.gameGui = gameGui;
        this.condition = condition;
        this.isSharing = isSharing;
        this.onRead = onRead;
        this.onClosed = onClosed;
        this.names = names;
        this.log = log;

        // Values arrive on redraw, except the results screen's, complete at open. A window closes
        // through Close, or Finalize when torn down; hiding leaves it open and is not listened for.
        addonLifecycle.RegisterListener(AddonEvent.PostRefresh, CrucibleWindows.Redrawn, OnRedrawn);
        addonLifecycle.RegisterListener(AddonEvent.PostSetup, CrucibleWindows.CompleteAtOpen, OnRedrawn);
        addonLifecycle.RegisterListener(
            AddonEvent.PostRequestedUpdate, CrucibleWindows.CompleteAtOpen, OnRedrawn);
        addonLifecycle.RegisterListener(AddonEvent.PreClose, CrucibleWindows.Closing, OnClosing);
        addonLifecycle.RegisterListener(AddonEvent.PreFinalize, CrucibleWindows.Closing, OnClosing);

        // Before the game handles the input: a Yes that feeds closes the team window as it is handled.
        addonLifecycle.RegisterListener(AddonEvent.PreReceiveEvent, CrucibleWindows.Team, OnTeamInput);
        addonLifecycle.RegisterListener(AddonEvent.PreReceiveEvent, Prompt, OnPromptInput);
        addonLifecycle.RegisterListener(AddonEvent.PostSetup, Prompt, OnPromptOpened);

        // The prompt's Finalize, since a Yes that feeds closes the team window before it (see
        // CrucibleFeedPick.PromptClosed).
        addonLifecycle.RegisterListener(AddonEvent.PreFinalize, Prompt, OnPromptClosed);
    }

    /// <summary>Unregisters everything the constructor wired.</summary>
    public void Dispose()
    {
        addonLifecycle.UnregisterListener(AddonEvent.PostRefresh, CrucibleWindows.Redrawn, OnRedrawn);
        addonLifecycle.UnregisterListener(AddonEvent.PostSetup, CrucibleWindows.CompleteAtOpen, OnRedrawn);
        addonLifecycle.UnregisterListener(
            AddonEvent.PostRequestedUpdate, CrucibleWindows.CompleteAtOpen, OnRedrawn);
        addonLifecycle.UnregisterListener(AddonEvent.PreClose, CrucibleWindows.Closing, OnClosing);
        addonLifecycle.UnregisterListener(AddonEvent.PreFinalize, CrucibleWindows.Closing, OnClosing);
        addonLifecycle.UnregisterListener(AddonEvent.PreReceiveEvent, CrucibleWindows.Team, OnTeamInput);
        addonLifecycle.UnregisterListener(AddonEvent.PreReceiveEvent, Prompt, OnPromptInput);
        addonLifecycle.UnregisterListener(AddonEvent.PostSetup, Prompt, OnPromptOpened);
        addonLifecycle.UnregisterListener(AddonEvent.PreFinalize, Prompt, OnPromptClosed);
    }

    /// <summary>
    /// Reads a window the player already has open, as when the character enters a board with the HUD
    /// up, or a fight ends with its loot window already showing.
    /// </summary>
    /// <param name="windowName">The window's internal name.</param>
    public void ReadIfOpen(string windowName)
    {
        try
        {
            if (!isSharing() || InCombat)
                return;

            var window = gameGui.GetAddonByName(windowName);
            if (window.IsNull || !window.IsVisible)
                return;

            Take(windowName, (AtkUnitBase*)window.Address);
        }
        catch (Exception ex)
        {
            Report(ex, windowName);
        }
    }

    /// <summary>Forgets any click or answer noted for a feed pick.</summary>
    public void ForgetPick() => feedPick.TakeConfirmedRow();

    /// <summary>True while the character is in combat, when nothing is read.</summary>
    private bool InCombat => condition[ConditionFlag.InCombat];

    private void OnRedrawn(AddonEvent type, AddonArgs args)
    {
        try
        {
            if (!isSharing() || InCombat)
                return;

            Take(args.AddonName, (AtkUnitBase*)args.Addon.Address);
        }
        catch (Exception ex)
        {
            // A handler that throws would escape into Dalamud's UI dispatch, so no failure leaves.
            Report(ex, args.AddonName);
        }
    }

    private void OnClosing(AddonEvent type, AddonArgs args)
    {
        // Taken first, so no pick outlives its window, even one closed while the sharing is off.
        // A gate that cannot be asked counts as closed, so nothing is read or sent.
        int? confirmedRow = null;
        bool sharing;
        try
        {
            if (args.AddonName == CrucibleWindows.Team)
                confirmedRow = feedPick.TakeConfirmedRow();

            sharing = isSharing();
        }
        catch (Exception ex)
        {
            Report(ex, args.AddonName);
            return;
        }

        if (!sharing)
            return;

        // A failed read, or a close during a fight, leaves this null; the close still goes in.
        CrucibleSnapshot? atClose = null;
        try
        {
            if (!InCombat)
                atClose = ReadSnapshot(args.AddonName, (AtkUnitBase*)args.Addon.Address);

            // A window can close through both events and is read at each; only the first reading can go
            // up (see CrucibleFeed.Close).
            log.Debug($"Crucible window {args.AddonName} closing ({type}).");
        }
        catch (Exception ex)
        {
            Report(ex, args.AddonName);
        }

        try
        {
            onClosed(args.AddonName, atClose, confirmedRow);
        }
        catch (Exception ex)
        {
            Report(ex, args.AddonName);
        }
    }

    /// <summary>Notes a click on a row of the team window's list.</summary>
    private void OnTeamInput(AddonEvent type, AddonArgs args)
    {
        try
        {
            // The event type is tested first: the window raises an event for every hover and focus.
            if (args is not AddonReceiveEventArgs input
                || (AtkEventType)input.AtkEventType != AtkEventType.ListItemClick
                || !isSharing() || InCombat)
            {
                return;
            }

            var data = (AtkEventData*)input.AtkEventData;
            int? row = data == null ? null : data->ListItemData.SelectedIndex;
            feedPick.Clicked(row, Environment.TickCount64);
        }
        catch (Exception ex)
        {
            ReportPick(ex);
        }
    }

    /// <summary>Notes a yes/no prompt opening while the team window is open.</summary>
    private void OnPromptOpened(AddonEvent type, AddonArgs args)
    {
        try
        {
            if (isSharing() && !InCombat && TeamWindowOpen)
                feedPick.PromptOpened(args.Addon.Address, Environment.TickCount64);
        }
        catch (Exception ex)
        {
            ReportPick(ex);
        }
    }

    /// <summary>Notes which button answers a yes/no prompt while the team window is open.</summary>
    private void OnPromptInput(AddonEvent type, AddonArgs args)
    {
        try
        {
            if (args is not AddonReceiveEventArgs input
                || (AtkEventType)input.AtkEventType != AtkEventType.ButtonClick
                || !isSharing() || InCombat || !TeamWindowOpen)
            {
                return;
            }

            feedPick.Answered(args.Addon.Address, input.EventParam);
        }
        catch (Exception ex)
        {
            ReportPick(ex);
        }
    }

    /// <summary>Notes a yes/no prompt closing; it reads nothing from it, so it needs no gate.</summary>
    private void OnPromptClosed(AddonEvent type, AddonArgs args)
    {
        try
        {
            feedPick.PromptClosed(args.Addon.Address);
        }
        catch (Exception ex)
        {
            ReportPick(ex);
        }
    }

    /// <summary>True while the team window exists, shown or hidden.</summary>
    private bool TeamWindowOpen => !gameGui.GetAddonByName(CrucibleWindows.Team).IsNull;

    /// <summary>
    /// Reads a window and reports the reading, if there is one (see <see cref="ReadSnapshot"/>).
    /// </summary>
    private void Take(string windowName, AtkUnitBase* window)
    {
        if (ReadSnapshot(windowName, window) is { } snapshot)
            onRead(windowName, snapshot);
    }

    /// <summary>
    /// Reads a window's values through its reader; a window holding no values, or values that are not a
    /// layout its reader knows, gives null.
    /// </summary>
    private CrucibleSnapshot? ReadSnapshot(string windowName, AtkUnitBase* window)
    {
        if (window == null || window->AtkValues == null || window->AtkValuesCount == 0)
            return null;

        var values = new AtkValueList(window->AtkValues, window->AtkValuesCount);
        return CrucibleWindows.Read(windowName, values, names);
    }

    private void Report(Exception ex, string windowName) =>
        LogFailure(ex, $"Could not read the Crucible window {windowName}");

    // Names no window: the prompt is the game's own and may be about something else.
    private void ReportPick(Exception ex) => LogFailure(ex, "Could not follow a Crucible feed pick");

    /// <summary>Logs a failure: in full the first time, a debug line when it repeats.</summary>
    private void LogFailure(Exception ex, string failure)
    {
        if (readFailures.IsFirstSighting(ex))
            log.Error(ex, $"{failure}.");
        else
            log.Debug(ex, $"{failure} again.");
    }
}
