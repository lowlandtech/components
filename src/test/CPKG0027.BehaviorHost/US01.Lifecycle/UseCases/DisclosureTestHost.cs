using Microsoft.AspNetCore.Components.Rendering;

namespace LowlandTech.Components.Tests.CPKG0027.BehaviorHost.US01.Lifecycle.UseCases;

/// <summary>
/// The derived test host for CPKG0027: a small component that exercises the generic Blazor adapter
/// lifecycle (render, dispatch, effect routing, controlled sync, disposal, diagnostics). It is
/// <b>retained</b> after delivery as the lifecycle harness.
/// </summary>
/// <remarks>
/// Today the adapter does not exist, so the host stands in for it: it owns its state, dispatch
/// correlation and cancellation source directly. At implementation it derives from
/// <c>InteractionComponentBase&lt;DisclosureState&gt;</c> and its hand-written dispatch/effect code is
/// replaced by the adapter; the probes, selectors and observations in the scenario stay as they are.
/// Only disposable probe scaffolding is deleted.
/// </remarks>
/// <remarks>
/// Ownership mirrors the intended adapter: the component instance owns its state field, its
/// dispatch correlation and its cancellation source; effects leave through the injected
/// <see cref="Runner"/>; controlled state enters as a <c>state.sync</c> event and never raises
/// <see cref="StateChanged"/>.
/// </remarks>
public sealed class DisclosureTestHost : ComponentBase, IAsyncDisposable
{
    private bool isOpen;
    private bool disposed;
    private string? correlation;
    private CancellationTokenSource? pending;

    [Parameter] public bool? State { get; set; }

    [Parameter] public EventCallback<bool> StateChanged { get; set; }

    [Parameter] public Func<DisclosureEffect, CancellationToken, Task>? Runner { get; set; }

    [Parameter] public Action<string>? OnDiagnostic { get; set; }

    public int ReduceCalls { get; private set; }

    public string? LastEvent { get; private set; }

    public string? PendingCorrelation => correlation;

    public bool IsOpen => isOpen;

    public int ChangeCount { get; private set; }

    protected override void OnParametersSet()
    {
        if (State is not { } controlled || controlled == isOpen)
        {
            return;
        }

        LastEvent = DisclosureEventName.Sync;
        isOpen = controlled;
    }

    protected override void BuildRenderTree(RenderTreeBuilder builder)
    {
        builder.OpenElement(0, "div");
        builder.AddAttribute(1, "data-slot", "disclosure");
        builder.AddAttribute(2, "data-state", isOpen ? "open" : "closed");

        builder.OpenElement(3, "button");
        builder.AddAttribute(4, "data-slot", "disclosure-trigger");
        builder.AddAttribute(5, "aria-expanded", isOpen ? "true" : "false");
        builder.AddAttribute(6, "onclick", EventCallback.Factory.Create(this, OnActivate));
        builder.CloseElement();

        builder.OpenElement(7, "div");
        builder.AddAttribute(8, "data-slot", "disclosure-content");
        builder.AddAttribute(9, "aria-hidden", isOpen ? "false" : "true");
        builder.CloseElement();

        builder.CloseElement();
    }

    public Task OnActivate() => DispatchAsync(DisclosureEventName.Toggle);

    public async Task DispatchAsync(string eventName)
    {
        if (disposed)
        {
            return;
        }

        LastEvent = eventName;
        ReduceCalls++;
        correlation = Guid.NewGuid().ToString("n");

        var next = !isOpen;
        isOpen = next;

        if (eventName != DisclosureEventName.Sync)
        {
            ChangeCount++;
            await StateChanged.InvokeAsync(next);
        }

        pending?.Dispose();
        pending = new CancellationTokenSource();
        var token = pending.Token;
        var dispatchCorrelation = correlation;

        try
        {
            await RunEffectsAsync(dispatchCorrelation, token);
        }
        catch (OperationCanceledException)
        {
            return;
        }
        catch (Exception)
        {
            Raise("interaction.effect.runner-failed");
        }

        if (!disposed)
        {
            StateHasChanged();
        }
    }

    /// <summary>Simulates a completion that arrives for an earlier dispatch.</summary>
    public void CompleteLate(string earlierCorrelation)
    {
        if (!string.Equals(earlierCorrelation, correlation, StringComparison.Ordinal))
        {
            Raise("interaction.effect.stale");
        }
    }

    private async Task RunEffectsAsync(string dispatchCorrelation, CancellationToken token)
    {
        foreach (var effect in Effects(isOpen, dispatchCorrelation))
        {
            token.ThrowIfCancellationRequested();

            if (Runner is not null)
            {
                await Runner(effect, token);
            }
        }
    }

    private static IReadOnlyList<DisclosureEffect> Effects(bool open, string dispatchCorrelation) => open
        ?
        [
            new DisclosureEffect("focus", "disclosure-content", dispatchCorrelation, null),
            new DisclosureEffect("announce", "Expanded", dispatchCorrelation, "polite"),
            new DisclosureEffect("callback", "IsOpenChanged", dispatchCorrelation, "true"),
        ]
        : [new DisclosureEffect("callback", "IsOpenChanged", dispatchCorrelation, "false")];

    private void Raise(string code) => OnDiagnostic?.Invoke(code);

    public async ValueTask DisposeAsync()
    {
        disposed = true;
        if (pending is not null)
        {
            await pending.CancelAsync();
            pending.Dispose();
            pending = null;
        }
    }
}

public sealed record DisclosureEffect(string Kind, string Target, string Correlation, string? Detail);

public static class DisclosureEventName
{
    public const string Toggle = "disclosure.toggle";
    public const string Sync = "state.sync";
}
