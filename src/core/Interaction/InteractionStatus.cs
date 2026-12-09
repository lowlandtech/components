namespace LowlandTech.Components.Core.Interaction;

/// <summary>
/// The outcome a local interaction behavior reports for one reduction.
/// </summary>
public enum InteractionStatus
{
    /// <summary>The state changed and the outcome carries the effects to run.</summary>
    Transitioned = 0,

    /// <summary>The behavior knows the event but a rule forbids it; the state is unchanged.</summary>
    Refused = 1,

    /// <summary>The event is not part of the contract or the input is not usable; the state is unchanged.</summary>
    Invalid = 2,
}
