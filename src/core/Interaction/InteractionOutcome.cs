namespace LowlandTech.Components.Core.Interaction;

/// <summary>
/// The result of reducing one state and one named event: the authoritative next state, the
/// data-only effects to run, or the named reason the change did not happen.
/// </summary>
/// <typeparam name="TState">The immutable interaction state the behavior reduces.</typeparam>
/// <remarks>
/// A reducer is a pure function of the state it is given, so host-controlled state is authoritative
/// by construction: there is no internal memory to reconcile. Effects keep their declared order and
/// a non-transitioned outcome never carries effects.
/// </remarks>
public sealed record InteractionOutcome<TState> where TState : notnull
{
    private static readonly InteractionEffect[] NoEffects = [];

    private InteractionOutcome(
        InteractionStatus status,
        TState state,
        InteractionEffect[] effects,
        InteractionDiagnostic? diagnostic)
    {
        Status = status;
        State = state;
        Effects = effects;
        Diagnostic = diagnostic;
    }

    /// <summary>Whether the reduction transitioned, refused or found the input invalid.</summary>
    public InteractionStatus Status { get; }

    /// <summary>The authoritative state after the reduction; unchanged unless transitioned.</summary>
    public TState State { get; }

    /// <summary>The data-only effects in declaration order; empty unless transitioned.</summary>
    public IReadOnlyList<InteractionEffect> Effects { get; }

    /// <summary>The stable reason a refusal or invalid input carries; null when transitioned.</summary>
    public InteractionDiagnostic? Diagnostic { get; }

    /// <summary>Whether this outcome transitioned.</summary>
    public bool HasTransitioned => Status == InteractionStatus.Transitioned;

    /// <summary>Creates a transitioned outcome.</summary>
    /// <param name="state">The authoritative next state.</param>
    /// <param name="effects">The effects to run, in order.</param>
    public static InteractionOutcome<TState> Transitioned(TState state, params InteractionEffect[] effects)
        => new(InteractionStatus.Transitioned, state, effects is { Length: > 0 } ? effects : NoEffects, null);

    /// <summary>Creates a transitioned outcome from an existing effect list.</summary>
    /// <param name="state">The authoritative next state.</param>
    /// <param name="effects">The effects to run, in order.</param>
    public static InteractionOutcome<TState> Transitioned(TState state, IReadOnlyList<InteractionEffect> effects)
        => new(InteractionStatus.Transitioned, state, effects is { Count: > 0 } ? [.. effects] : NoEffects, null);

    /// <summary>Creates a refused outcome that keeps the given state.</summary>
    /// <param name="state">The unchanged state.</param>
    /// <param name="code">The diagnostic code, normally <see cref="InteractionDiagnostic.RefusedCode"/>.</param>
    /// <param name="message">An optional human-readable detail.</param>
    public static InteractionOutcome<TState> Refused(TState state, string code, string message = "")
        => new(InteractionStatus.Refused, state, NoEffects, new InteractionDiagnostic(code, message));

    /// <summary>Creates an invalid outcome that keeps the given state.</summary>
    /// <param name="state">The unchanged state.</param>
    /// <param name="code">The diagnostic code, normally <see cref="InteractionDiagnostic.UnknownEventCode"/>.</param>
    /// <param name="message">An optional human-readable detail.</param>
    public static InteractionOutcome<TState> Invalid(TState state, string code, string message = "")
        => new(InteractionStatus.Invalid, state, NoEffects, new InteractionDiagnostic(code, message));
}
