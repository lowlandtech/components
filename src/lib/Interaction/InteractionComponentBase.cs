namespace LowlandTech.Components.Interaction;

using LowlandTech.Components.Core.Interaction;

/// <summary>
/// The Blazor adapter that attaches a typed <see cref="IInteractionBehavior{TState}"/> to a component
/// lifecycle: it owns the per-instance state, dispatches named events, renders from the reduced state,
/// routes effects through the host's <see cref="IInteractionEffectRunner"/>, and stops owning work when
/// the component is disposed.
/// </summary>
/// <typeparam name="TState">The immutable interaction state the behavior reduces.</typeparam>
/// <remarks>
/// The adapter is the local behavior layer only: it never starts an application transition. A
/// <see cref="CallbackEffect"/> is where a host may decide to drive the existing application seam.
/// A controlled <see cref="State"/> parameter enters as a <see cref="StateSyncEvent"/> and never raises
/// <see cref="StateChanged"/>; disposal cancels pending effects, and a completion for a superseded
/// dispatch is refused as a stale effect.
/// </remarks>
public abstract class InteractionComponentBase<TState> : ComponentBase, IAsyncDisposable
    where TState : notnull
{
    /// <summary>The stale-completion diagnostic code.</summary>
    public const string StaleEffectCode = "interaction.effect.stale";

    /// <summary>The effect-runner failure diagnostic code.</summary>
    public const string EffectFailureCode = "interaction.effect.runner-failed";

    private CancellationTokenSource? pending;
    private bool disposed;

    /// <summary>The host-controlled state; when supplied it is authoritative.</summary>
    [Parameter]
    public TState? State { get; set; }

    /// <summary>Raised once per transitioned state, never for a controlled sync.</summary>
    [Parameter]
    public EventCallback<TState> StateChanged { get; set; }

    /// <summary>The host's effect runner; a no-op runner is used when it is not supplied.</summary>
    [Parameter]
    public IInteractionEffectRunner? Effects { get; set; }

    /// <summary>Receives the adapter's diagnostics, for example a stale or failed effect.</summary>
    [Parameter]
    public Action<InteractionDiagnostic>? OnDiagnostic { get; set; }

    /// <summary>The behavior this component reduces.</summary>
    protected abstract IInteractionBehavior<TState> Behavior { get; }

    /// <summary>The state used when the host supplies no controlled value.</summary>
    protected abstract TState InitialState { get; }

    /// <summary>The authoritative state to render.</summary>
    protected TState Current { get; private set; } = default!;

    /// <summary>How many reductions ran for this instance.</summary>
    public int ReduceCount { get; private set; }

    /// <summary>The name of the last event the adapter dispatched.</summary>
    public string? LastEventName { get; private set; }

    /// <summary>The correlation id of the current dispatch, when effects are pending.</summary>
    public string? DispatchCorrelation { get; private set; }

    /// <inheritdoc />
    protected override void OnInitialized()
    {
        Current = State ?? InitialState;
    }

    /// <inheritdoc />
    protected override void OnParametersSet()
    {
        if (State is { } controlled && !EqualityComparer<TState>.Default.Equals(controlled, Current))
        {
            SyncControlled(controlled);
        }
    }

    /// <summary>Reduces one event against the current state without publishing it.</summary>
    /// <param name="event">The event to reduce.</param>
    /// <returns>The outcome of the reduction.</returns>
    protected InteractionOutcome<TState> Reduce(InteractionEvent @event)
    {
        ReduceCount++;
        return Behavior.Reduce(Current, @event);
    }

    /// <summary>Dispatches one event through the behavior, then renders and reraises the result.</summary>
    /// <param name="event">The event to dispatch.</param>
    protected async Task DispatchAsync(InteractionEvent @event)
    {
        if (disposed)
        {
            return;
        }

        LastEventName = @event.Name;
        var outcome = Reduce(@event);

        if (!outcome.HasTransitioned)
        {
            Report(outcome.Diagnostic);
            StateHasChanged();
            return;
        }

        Current = outcome.State;
        await StateChanged.InvokeAsync(Current);

        if (disposed)
        {
            return;
        }

        StateHasChanged();

        if (outcome.Effects.Count > 0)
        {
            await RunEffectsAsync(outcome.Effects);
        }
    }

    /// <summary>Reports a completion that belongs to a superseded dispatch.</summary>
    /// <param name="correlation">The correlation id the completion carries.</param>
    protected void RefuseStaleCompletion(string correlation)
    {
        if (!string.Equals(correlation, DispatchCorrelation, StringComparison.Ordinal))
        {
            Report(new InteractionDiagnostic(StaleEffectCode));
        }
    }

    private void SyncControlled(TState controlled)
    {
        LastEventName = StateSyncEvent.EventName;
        var outcome = Reduce(new StateSyncEvent());

        // A behavior that does not know state.sync reports Invalid; the host value is then
        // adopted as-is, so a controlled value is never silently overwritten or dropped.
        Current = outcome.HasTransitioned ? outcome.State : controlled;
        DispatchCorrelation = null;
        StateHasChanged();
    }

    private async Task RunEffectsAsync(IReadOnlyList<InteractionEffect> effects)
    {
        var correlation = Guid.NewGuid().ToString("n");
        DispatchCorrelation = correlation;

        if (pending is not null)
        {
            await pending.CancelAsync();
            pending.Dispose();
        }

        pending = new CancellationTokenSource();
        var token = pending.Token;
        var runner = Effects ?? NullInteractionEffectRunner.Instance;

        foreach (var effect in effects)
        {
            if (disposed || token.IsCancellationRequested)
            {
                return;
            }

            try
            {
                await runner.RunAsync(effect, token);
            }
            catch (OperationCanceledException)
            {
                return;
            }
            catch (Exception)
            {
                Report(new InteractionDiagnostic(EffectFailureCode));
                return;
            }
        }
    }

    private void Report(InteractionDiagnostic? diagnostic)
    {
        if (diagnostic is not null)
        {
            OnDiagnostic?.Invoke(diagnostic);
        }
    }

    /// <inheritdoc />
    public async ValueTask DisposeAsync()
    {
        disposed = true;

        if (pending is not null)
        {
            await pending.CancelAsync();
            pending.Dispose();
            pending = null;
        }

        OnDiagnostic = null;
        GC.SuppressFinalize(this);
    }
}

