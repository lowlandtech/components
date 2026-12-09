namespace LowlandTech.Components.Interaction;

using LowlandTech.Components.Core.Interaction;

/// <summary>
/// The event the adapter dispatches when a host-controlled state parameter changes, so a controlled
/// value enters the same reduction path as a user event instead of overwriting component state.
/// </summary>
public sealed record StateSyncEvent : InteractionEvent
{
    /// <summary>The stable name of the controlled-state sync event.</summary>
    public const string EventName = "state.sync";

    /// <summary>Creates the sync event.</summary>
    public StateSyncEvent()
        : base(EventName)
    {
    }
}
