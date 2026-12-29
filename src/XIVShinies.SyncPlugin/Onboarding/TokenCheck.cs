using XIVShinies.SyncPlugin.Api;

namespace XIVShinies.SyncPlugin.Onboarding;

/// <summary>What the wizard currently knows about the token the user pasted.</summary>
public enum TokenCheckState
{
    /// <summary>No probe has been made, or the token changed since the last one.</summary>
    NotChecked,

    /// <summary>A probe is in flight.</summary>
    Checking,

    /// <summary>The server recognized the token.</summary>
    Valid,

    /// <summary>The token is wrong. Only the user can fix this.</summary>
    Invalid,

    /// <summary>The check got no verdict. The token may be perfectly good.</summary>
    Unreachable,

    /// <summary>The plugin refused to send the check. Only a changed setting can fix this.</summary>
    NotSent,
}

/// <summary>
/// Interprets a <c>GET /me</c> probe for the onboarding wizard.
/// </summary>
/// <remarks>
/// It separates <b>"your token is wrong"</b>, <b>"the check got no verdict"</b> and <b>"it was never
/// sent"</b>. Merging them would blame the user for an outage, or leave them retrying what cannot work.
/// </remarks>
public static class TokenCheck
{
    /// <summary>Maps the outcome of the probe onto what the wizard should say about it.</summary>
    public static TokenCheckState FromApiStatus(ApiStatus status) => status switch
    {
        ApiStatus.Ok => TokenCheckState.Valid,

        // A 401 never heals on retry: unknown, revoked, or malformed.
        ApiStatus.InvalidToken => TokenCheckState.Invalid,

        // Every check starts with a well-formed token, so the backend setting stopped this, not the token.
        ApiStatus.NotConfigured => TokenCheckState.NotSent,

        // A timeout, a 500, the kill switch, or an unknown status says nothing about the token.
        _ => TokenCheckState.Unreachable,
    };
}
