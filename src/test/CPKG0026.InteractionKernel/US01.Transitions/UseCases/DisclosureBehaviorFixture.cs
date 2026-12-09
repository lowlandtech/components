using LowlandTech.Components.Core.Interaction;

namespace LowlandTech.Components.Tests.CPKG0026.InteractionKernel.US01.Transitions.UseCases;

/// <summary>
/// The test-side disclosure behavior used by CPKG0026. It is a fixture over the production
/// <see cref="IInteractionBehavior{TState}"/> contract: the state, the typed events and the behavior
/// live in the test project because a disclosure is one example of the generic kernel, not kernel code.
/// </summary>
public sealed record DisclosureState(bool IsOpen, bool Collapsible = true);

/// <summary>The user event that opens or closes a disclosure.</summary>
public sealed record DisclosureToggle : InteractionEvent
{
    /// <summary>Creates the toggle event.</summary>
    public DisclosureToggle()
        : base("disclosure.toggle")
    {
    }
}

/// <summary>The event that asks a disclosure to close.</summary>
public sealed record DisclosureCollapse : InteractionEvent
{
    /// <summary>Creates the collapse event.</summary>
    public DisclosureCollapse()
        : base("disclosure.collapse")
    {
    }
}

/// <summary>An event no disclosure behavior dispatches.</summary>
public sealed record DisclosureUnpublished : InteractionEvent
{
    /// <summary>Creates the unpublished event.</summary>
    public DisclosureUnpublished()
        : base("disclosure.unpublished")
    {
    }
}

/// <summary>
/// Reference behavior for the fixture: single-item disclosure rules with focus, announcement and
/// callback effects.
/// </summary>
public sealed class DisclosureBehaviorFixture : IInteractionBehavior<DisclosureState>
{
    /// <inheritdoc />
    public InteractionOutcome<DisclosureState> Reduce(DisclosureState state, InteractionEvent @event)
    {
        switch (@event)
        {
            case DisclosureToggle when !state.Collapsible && state.IsOpen:
            case DisclosureCollapse when !state.Collapsible && state.IsOpen:
                return InteractionOutcome<DisclosureState>.Refused(state, InteractionDiagnostic.RefusedCode);

            case DisclosureToggle when !state.IsOpen:
                return InteractionOutcome<DisclosureState>.Transitioned(
                    state with { IsOpen = true },
                    new FocusEffect("disclosure-content"),
                    new AnnounceEffect("Expanded"),
                    new CallbackEffect("IsOpenChanged", true));

            case DisclosureToggle:
                return InteractionOutcome<DisclosureState>.Transitioned(
                    state with { IsOpen = false },
                    new CallbackEffect("IsOpenChanged", false));

            case DisclosureCollapse:
                return InteractionOutcome<DisclosureState>.Transitioned(
                    state with { IsOpen = false },
                    new CallbackEffect("IsOpenChanged", false));

            default:
                return InteractionOutcome<DisclosureState>.Invalid(state, InteractionDiagnostic.UnknownEventCode);
        }
    }
}

/// <summary>A behavior that fails, used for the exception case.</summary>
public sealed class ThrowingDisclosureBehavior : IInteractionBehavior<DisclosureState>
{
    /// <inheritdoc />
    public InteractionOutcome<DisclosureState> Reduce(DisclosureState state, InteractionEvent @event)
        => throw new InvalidOperationException("disclosure behavior failed");
}
