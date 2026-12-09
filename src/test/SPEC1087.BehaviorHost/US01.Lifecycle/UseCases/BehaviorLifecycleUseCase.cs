namespace LowlandTech.Components.Tests.SPEC1087.BehaviorHost.US01.Lifecycle;

/// <summary>
/// Test-side use case for CPKG0027-US01-SC01: the Blazor adapter owns a behavior instance, turns UI
/// input and host parameter changes into events, routes effects through an injected runner, and stops
/// touching the render tree once disposed. Planning inventory only.
/// </summary>
/// <remarks>
/// Production seam (absent today): <c>LowlandTech.Components.Interaction</c> under
/// <c>src/lib/Interaction</c>, consuming the CPKG0026 kernel:
/// <list type="bullet">
/// <item><c>InteractionComponentBase&lt;TState&gt;</c> : <c>ComponentBase</c>, <c>IAsyncDisposable</c></item>
/// <item>parameters <c>[Parameter] TState? State</c> and <c>[Parameter] EventCallback&lt;TState&gt; StateChanged</c></item>
/// <item><c>protected void Dispatch(InteractionEvent @event)</c>, <c>protected abstract IInteractionBehavior&lt;TState&gt; Behavior { get; }</c></item>
/// <item><c>[Inject] IInteractionEffectRunner Effects</c> with <c>Task RunAsync(IInteractionEffect effect, CancellationToken ct)</c></item>
/// <item>diagnostic codes <c>interaction.effect.stale</c>, <c>interaction.effect.runner-failed</c></item>
/// </list>
/// The adapter holds mutable state per instance only. It never calls a transition client, never owns a
/// document and never re-implements CPKG0024's request/refusal/conflict/in-flight rules: a host callback
/// effect is where an application action may start.
/// </remarks>
public static class BehaviorLifecycleUseCase
{
    public enum Category
    {
        Green,
        Blue,
        Red,
    }

    /// <summary>One planned adapter case: the host component state, the UI action, and the named observations.</summary>
    public sealed record Case(string Uac, Category Category, string Setup, string Action, string Expects, string Effects);

    /// <summary>Representative host: a disclosure behavior plus a recording effect runner.</summary>
    public sealed record HostFixture(string Component, string ControlledState, string Runner);

    public static HostFixture DisclosureHost(string state = "uncontrolled") => new(
        Component: "DisclosureHost : InteractionComponentBase<DisclosureState> over the CPKG0026 disclosure behavior",
        ControlledState: state,
        Runner: "RecordingEffectRunner records (effect type, correlation id, cancellation token state) in call order");

    /// <summary>Successful adaptation, including the alternate success where the host supplies the state.</summary>
    public static IReadOnlyList<Case> Green { get; } =
    [
        new("01", Category.Green, "uncontrolled host, behavior default collapsed", "render", "renders data-state=closed; Reduce is not called during render", "none"),
        new("02", Category.Green, "uncontrolled host, trigger click", "click once", "re-renders data-state=open; Reduce called once; StateChanged raised once with IsOpen=true", "focus then announce routed to the runner"),
        new("03", Category.Green, "uncontrolled host, transition returning three effects", "click once", "the adapter awaits the runner for each effect in order and performs no focus/JS call itself", "runner observed three calls tagged with the event correlation id"),
    ];

    /// <summary>Anticipated non-success with its deterministic follow-up.</summary>
    public static IReadOnlyList<Case> Blue { get; } =
    [
        new("04", Category.Blue, "host sets the controlled State parameter to expanded", "parameter change", "the adapter dispatches the sync as an explicit state.sync event; on refusal it keeps the host value and raises no StateChanged", "none"),
        new("05", Category.Blue, "host disposed while an effect awaits", "dispose", "the pending effect is cancelled and its completion neither renders nor raises StateChanged", "runner observed the cancellation token cancelled"),
    ];

    /// <summary>Invalid or failing conditions with their diagnostic and stop outcome.</summary>
    public static IReadOnlyList<Case> Red { get; } =
    [
        new("06", Category.Red, "result for a correlation id the adapter no longer owns", "late completion", "reports interaction.effect.stale, leaves the current state untouched and raises no StateChanged", "no further runner call"),
        new("07", Category.Red, "runner throws for a focus effect", "click once", "reports interaction.effect.runner-failed, keeps the transitioned state and survives the render, no exception escapes the renderer", "none"),
    ];

    public static IReadOnlyList<Case> All { get; } = [.. Green, .. Blue, .. Red];

    public static Case CaseFor(string uac) => All.Single(x => x.Uac == uac);
}
