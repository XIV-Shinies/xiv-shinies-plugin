using XIVShinies.SyncPlugin.Api;

namespace XIVShinies.SyncPlugin.Onboarding;

/// <summary>What the token box should be telling the user right now.</summary>
public enum TokenFeedbackKind
{
    /// <summary>Nothing has been typed yet.</summary>
    Empty,

    /// <summary>Something is typed, but it is not shaped like a token.</summary>
    Malformed,

    /// <summary>A well-formed token that has not been checked with the server.</summary>
    ReadyToVerify,

    /// <summary>A probe is in flight.</summary>
    Checking,

    /// <summary>The server recognized the token.</summary>
    Accepted,

    /// <summary>The server rejected the token. Only the user can fix it.</summary>
    Rejected,

    /// <summary>The check got no verdict on the token, which may be perfectly good.</summary>
    Unreachable,

    /// <summary>The plugin refused to send the check, because of its own settings.</summary>
    NotSent,
}

/// <summary>
/// Chooses which message the token box shows, from what is typed and what the last check concluded.
/// </summary>
/// <remarks>The window only maps each kind to a color and a sentence.</remarks>
public static class TokenFeedback
{
    /// <summary>Decides what to say about the token as it currently stands.</summary>
    /// <param name="check">What the last probe concluded, if any.</param>
    /// <param name="token">The text currently in the box.</param>
    public static TokenFeedbackKind For(TokenCheckState check, string? token) => check switch
    {
        TokenCheckState.Checking => TokenFeedbackKind.Checking,
        TokenCheckState.Valid => TokenFeedbackKind.Accepted,
        TokenCheckState.Invalid => TokenFeedbackKind.Rejected,
        TokenCheckState.Unreachable => TokenFeedbackKind.Unreachable,
        TokenCheckState.NotSent => TokenFeedbackKind.NotSent,

        // Unchecked: an empty box needs an instruction, a malformed one a correction, and a
        // well-formed one a nudge to press Verify.
        _ when string.IsNullOrEmpty(token) => TokenFeedbackKind.Empty,
        _ when !TokenFormat.IsWellFormed(token) => TokenFeedbackKind.Malformed,
        _ => TokenFeedbackKind.ReadyToVerify,
    };
}
