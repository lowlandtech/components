namespace LowlandTech.Components.Tests.SPEC1086.InteractionKernel.US01.Transitions.UseCases;

/// <summary>
/// TEMPORARY stand-in for <c>LowlandTech.Components.Core.Interaction</c> (CPKG0026).
/// It exists only so the refinement use case can execute a real reduce and capture
/// typed observations before the production kernel exists. Implementation deletes
/// this file and points the use case at the production contracts.
/// </summary>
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
public sealed class DummyDisclosureBehavior : IDisclosureBehavior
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
