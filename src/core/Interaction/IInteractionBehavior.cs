namespace LowlandTech.Components.Core.Interaction;

/// <summary>
/// A local interaction behavior: a pure reducer from the current state and one named event to the
/// next state, the effects to run, or the named reason the change did not happen.
/// </summary>
/// <typeparam name="TState">The immutable interaction state the behavior reduces.</typeparam>
/// <remarks>
/// Implementations are framework-neutral. They must not perform I/O, mutate the state they receive,
/// or catch a failure to hide it; a throwing reduction surfaces to the caller, and recovery belongs
/// to the Blazor adapter that owns the component lifecycle.
/// </remarks>
public interface IInteractionBehavior<TState> where TState : notnull
{
    /// <summary>Reduces one state and one event.</summary>
    /// <param name="state">The authoritative current state; it is not mutated.</param>
    /// <param name="event">The named event to reduce.</param>
    /// <returns>The next state with its effects, a refusal, or an invalid-input diagnostic.</returns>
    InteractionOutcome<TState> Reduce(TState state, InteractionEvent @event);
}
