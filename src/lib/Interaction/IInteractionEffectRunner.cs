namespace LowlandTech.Components.Interaction;

using LowlandTech.Components.Core.Interaction;

/// <summary>
/// Runs the data-only effects a transition produced, in the order they were declared.
/// </summary>
/// <remarks>
/// The runner belongs to the host because focus and announcement need Blazor or JavaScript interop.
/// The adapter only routes effects here; a behavior never touches the DOM.
/// </remarks>
public interface IInteractionEffectRunner
{
    /// <summary>Runs one effect.</summary>
    /// <param name="effect">The effect to run.</param>
    /// <param name="cancellationToken">Cancels the effect when the component is disposed.</param>
    ValueTask RunAsync(InteractionEffect effect, CancellationToken cancellationToken = default);
}

/// <summary>
/// The runner used when a host registers none: every effect is a no-op, so an unregistered host still
/// renders and callbacks without throwing.
/// </summary>
public sealed class NullInteractionEffectRunner : IInteractionEffectRunner
{
    /// <summary>The shared instance.</summary>
    public static NullInteractionEffectRunner Instance { get; } = new();

    private NullInteractionEffectRunner()
    {
    }

    /// <inheritdoc />
    public ValueTask RunAsync(InteractionEffect effect, CancellationToken cancellationToken = default)
        => ValueTask.CompletedTask;
}
