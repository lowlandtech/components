namespace LowlandTech.Components.Tests.CPKG0026.InteractionKernel.US01.Transitions.UseCases;

/// <summary>
/// The test-side disclosure behavior fixture for CPKG0026. It is <b>retained</b> after delivery:
/// the scenario keeps using it as the fixture behavior over the production kernel.
/// </summary>
/// <remarks>
/// Today the production kernel does not exist, so this file also carries a mirror of the intended
/// contract (<see cref="DisclosureState"/>, <see cref="DisclosureEvent"/>, <see cref="InteractionOutcome"/>,
/// <see cref="InteractionStatus"/>, the effects and the diagnostic) and the behavior reduces through
/// them. At implementation the mirrored contract types are deleted and replaced by
/// <c>LowlandTech.Components.Core.Interaction</c>; <see cref="DisclosureBehaviorFixture"/> then
/// implements the production <c>IInteractionBehavior&lt;DisclosureState&gt;</c> and stays in the
/// scenario as the fixture. Only disposable probe scaffolding is deleted.
/// </remarks>
public sealed record DisclosureState(bool IsOpen, bool Collapsible = true);

public abstract record DisclosureEvent(string Name)
{
    public sealed record Toggle() : DisclosureEvent("disclosure.toggle");

    public sealed record Collapse() : DisclosureEvent("disclosure.collapse");

    public sealed record Unknown() : DisclosureEvent("disclosure.unpublished");
}

public enum InteractionStatus
{
    Transitioned,
    Refused,
    Invalid,
}

public abstract record DisclosureEffect;

public sealed record FocusEffect(string Target) : DisclosureEffect;

public sealed record AnnounceEffect(string Text, bool Polite) : DisclosureEffect;

public sealed record CallbackEffect(string Name, bool Value) : DisclosureEffect;

public sealed record InteractionDiagnostic(string Code);

public sealed record InteractionOutcome(
    InteractionStatus Status,
    DisclosureState State,
    IReadOnlyList<DisclosureEffect> Effects,
    InteractionDiagnostic? Diagnostic = null);

public interface IDisclosureBehavior
{
    InteractionOutcome Reduce(DisclosureState state, DisclosureEvent @event);
}

/// <summary>
/// The temporary reference behavior. The single/multiple and collapsible rules are
/// the ones CPKG0028 must share; nothing here is product code.
/// </summary>
public sealed class DisclosureBehaviorFixture : IDisclosureBehavior
{
    public InteractionOutcome Reduce(DisclosureState state, DisclosureEvent @event)
    {
        switch (@event)
        {
            case DisclosureEvent.Toggle when IsCollapsibleGroup(state) is false && state.IsOpen:
                return new InteractionOutcome(
                    InteractionStatus.Refused,
                    state,
                    [],
                    new InteractionDiagnostic("interaction.event.refused"));

            case DisclosureEvent.Toggle:
                return new InteractionOutcome(
                    InteractionStatus.Transitioned,
                    state with { IsOpen = !state.IsOpen },
                    state.IsOpen
                        ? []
                        : [new FocusEffect("disclosure-content"), new AnnounceEffect("Expanded", Polite: true), new CallbackEffect("IsOpenChanged", true)]);

            case DisclosureEvent.Collapse when IsCollapsibleGroup(state) is false && state.IsOpen:
                return new InteractionOutcome(
                    InteractionStatus.Refused,
                    state,
                    [],
                    new InteractionDiagnostic("interaction.event.refused"));

            case DisclosureEvent.Collapse:
                return new InteractionOutcome(
                    InteractionStatus.Transitioned,
                    state with { IsOpen = false },
                    [new CallbackEffect("IsOpenChanged", false)]);

            default:
                return new InteractionOutcome(
                    InteractionStatus.Invalid,
                    state,
                    [],
                    new InteractionDiagnostic("interaction.event.unknown"));
        }
    }

    private static bool IsCollapsibleGroup(DisclosureState state) => state.Collapsible;
}

/// <summary>A behavior that fails, used for the Red exception case.</summary>
public sealed class ThrowingDisclosureBehavior : IDisclosureBehavior
{
    public InteractionOutcome Reduce(DisclosureState state, DisclosureEvent @event)
        => throw new InvalidOperationException("disclosure behavior failed");
}
