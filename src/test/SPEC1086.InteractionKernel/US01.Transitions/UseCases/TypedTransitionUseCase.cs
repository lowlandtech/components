namespace LowlandTech.Components.Tests.SPEC1086.InteractionKernel.US01.Transitions;

/// <summary>
/// Test-side use case for CPKG0026-US01-SC01: a typed interaction behavior reduces a host-supplied
/// state and a named event into a next state plus data-only effects, a business refusal, or a
/// diagnostic. Planning inventory only; no product behavior is implemented here.
/// </summary>
/// <remarks>
/// Production seam (absent today): <c>LowlandTech.Components.Core.Interaction</c> under
/// <c>src/core/Interaction</c>. The scenario will call, once CPKG0026 lands:
/// <list type="bullet">
/// <item><c>IInteractionBehavior&lt;TState&gt;.Reduce(TState state, InteractionEvent @event)</c></item>
/// <item><c>InteractionOutcome&lt;TState&gt;</c> carrying <c>Status</c>, <c>State</c>, <c>Effects</c>, <c>Diagnostic</c></item>
/// <item><c>InteractionStatus.Transitioned | Refused | Invalid</c></item>
/// <item><c>InteractionEffect</c> records (focus, announcement, host callback) tagged with the event correlation id</item>
/// <item>diagnostic codes <c>interaction.event.unknown</c>, <c>interaction.event.refused</c></item>
/// </list>
/// The reducer is a pure function: the state it is given is authoritative (controlled state needs no
/// separate binding type), it holds no prior-call memory, and it never performs I/O.
/// </remarks>
public static class TypedTransitionUseCase
{
    public enum Category
    {
        Green,
        Blue,
        Red,
    }

    /// <summary>One planned case: deterministic input, the reduce action, and its named observations.</summary>
    public sealed record Case(string Uac, Category Category, string Input, string Action, string Expects, string Effects);

    /// <summary>Representative disclosure fixture: one boolean state and one toggle event.</summary>
    public sealed record DisclosureFixture(bool IsOpen, string EventName, string CorrelationId);

    public static DisclosureFixture Collapsed(string eventName = "disclosure.toggle", string correlationId = "c-01")
        => new(IsOpen: false, eventName, correlationId);

    public static DisclosureFixture Expanded(string eventName = "disclosure.toggle", string correlationId = "c-02")
        => new(IsOpen: true, eventName, correlationId);

    /// <summary>Expected successful transitions, including the reverse (close) alternate success.</summary>
    public static IReadOnlyList<Case> Green { get; } =
    [
        new("01", Category.Green, "collapsed state + disclosure.toggle", "reduce once", "transitioned", "none"),
        new("02", Category.Green, "collapsed state + disclosure.toggle with correlation c-01", "reduce once", "transitioned", "focus(target=content), announce(text=Expanded, polite), callback(name=IsOpen, value=true) in that order, each tagged c-01"),
        new("06", Category.Green, "expanded host state + disclosure.toggle", "reduce once", "transitioned", "none; the given state, not a remembered one, decides the direction"),
    ];

    /// <summary>Anticipated non-success the contract names deterministically.</summary>
    public static IReadOnlyList<Case> Blue { get; } =
    [
        new("03", Category.Blue, "expanded state + disclosure.collapse on a non-collapsible single item", "reduce once", "refused", "none; diagnostic interaction.event.refused; state unchanged"),
    ];

    /// <summary>Invalid input or exception, with the diagnostic and the stop/escalation outcome.</summary>
    public static IReadOnlyList<Case> Red { get; } =
    [
        new("04", Category.Red, "any state + undispatched event name", "reduce once", "invalid", "none; diagnostic interaction.event.unknown; state unchanged"),
        new("05", Category.Red, "behavior whose reduce throws", "reduce once", "throws", "the exception reaches the caller unchanged; no outcome, no effects"),
    ];

    public static IReadOnlyList<Case> All { get; } = [.. Green, .. Blue, .. Red];

    public static Case CaseFor(string uac) => All.Single(x => x.Uac == uac);
}
