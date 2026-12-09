namespace LowlandTech.Components.Core.Interaction;

/// <summary>
/// A data-only side effect a transition asks its host to run.
/// </summary>
/// <remarks>
/// Effects exist so focus, announcement and host callbacks do not enter the reducer. A host
/// executes them in order through its own adapter; the contracts carry no service, delegate,
/// cancellation token or element reference.
/// </remarks>
public abstract record InteractionEffect;

/// <summary>Asks the host to move focus to the named target.</summary>
/// <param name="Target">The stable identifier of the element that should receive focus.</param>
public sealed record FocusEffect(string Target) : InteractionEffect;

/// <summary>Asks the host to announce text through its polite or assertive channel.</summary>
/// <param name="Text">The text to announce.</param>
/// <param name="Politeness">The announcement politeness; polite by default.</param>
public sealed record AnnounceEffect(string Text, AnnouncementPoliteness Politeness = AnnouncementPoliteness.Polite)
    : InteractionEffect;

/// <summary>Asks the host to raise a callback effect, for example a component's changed callback.</summary>
/// <param name="Name">The stable callback name.</param>
/// <param name="Value">The immutable value to report, when the callback has one.</param>
public sealed record CallbackEffect(string Name, object? Value = null) : InteractionEffect;

/// <summary>How a host should announce text to assistive technology.</summary>
public enum AnnouncementPoliteness
{
    /// <summary>Announce at the next natural pause.</summary>
    Polite = 0,

    /// <summary>Announce immediately.</summary>
    Assertive = 1,
}
