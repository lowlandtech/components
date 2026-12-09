using LowlandTech.Components.Core.Interaction;
using LowlandTech.Components.Interaction;
using LowlandTech.Components.Tests.CPKG0026.InteractionKernel.US01.Transitions.UseCases;
using Microsoft.AspNetCore.Components.Rendering;

namespace LowlandTech.Components.Tests.CPKG0027.BehaviorHost.US01.Lifecycle.UseCases;

/// <summary>
/// The derived test host for CPKG0027: a small component over the generic Blazor adapter that
/// exercises the lifecycle (render, dispatch, effect routing, controlled sync, disposal, diagnostics).
/// It is retained after delivery as the lifecycle harness.
/// </summary>
/// <remarks>
/// The disclosure state and behavior come from the CPKG0026 fixture; the production contract and the
/// adapter are real. The selectors (<c>data-slot</c>, <c>data-state</c>, trigger button) are the ones
/// the scenario asserts, so a later component rebind keeps the same observations.
/// </remarks>
public sealed class DisclosureTestHost : InteractionComponentBase<DisclosureState>
{
    private readonly DisclosureBehaviorFixture behavior = new();

    /// <summary>How many reductions the adapter ran.</summary>
    public int ReduceCalls => ReduceCount;

    /// <summary>The name of the last dispatched event.</summary>
    public string? LastEvent => LastEventName;

    /// <summary>The correlation id of the current dispatch.</summary>
    public string? PendingCorrelation => DispatchCorrelation;

    /// <summary>Simulates a completion that arrives for an earlier dispatch.</summary>
    /// <param name="earlierCorrelation">The stale correlation id.</param>
    public void CompleteLate(string earlierCorrelation) => RefuseStaleCompletion(earlierCorrelation);

    /// <summary>Dispatches the disclosure toggle, as the trigger button does.</summary>
    public Task Activate() => DispatchAsync(new DisclosureToggle());

    /// <inheritdoc />
    protected override IInteractionBehavior<DisclosureState> Behavior => behavior;

    /// <inheritdoc />
    protected override DisclosureState InitialState => new(IsOpen: false);

    /// <inheritdoc />
    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        var open = Current.IsOpen;

        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "data-slot", "disclosure");
        builder.AddAttribute(2, "data-state", open ? "open" : "closed");

        builder.OpenElement(3, "button");
        builder.AddAttribute(4, "data-slot", "disclosure-trigger");
        builder.AddAttribute(5, "aria-expanded", open ? "true" : "false");
        builder.AddAttribute(6, "onclick", EventCallback.Factory.Create(this, Activate));
        builder.CloseElement();

        builder.OpenElement(7, "div");
        builder.AddAttribute(8, "data-slot", "disclosure-content");
        builder.AddAttribute(9, "aria-hidden", open ? "false" : "true");
        builder.CloseElement();

        builder.CloseElement();
    }
}
