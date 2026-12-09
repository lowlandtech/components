using LowlandTech.Components.Core.Interaction;
using LowlandTech.Components.Interaction;
using LowlandTech.Components.Tests.CPKG0026.InteractionKernel.US01.Transitions.UseCases;
using LowlandTech.Components.Tests.Refinement;

using IUseCase = LowlandTech.Components.Tests.Refinement.IUseCase;

namespace LowlandTech.Components.Tests.CPKG0027.BehaviorHost.US01.Lifecycle.UseCases;

/// <summary>
/// Test-side use case for CPKG0027-US01-SC01. It drives <see cref="DisclosureTestHost"/> — a derived
/// host over the production Blazor adapter — through render, dispatch, controlled sync, disposal and
/// effect-failure paths, and captures one typed observation per acceptance criterion.
/// </summary>
/// <remarks>
/// The adapter is the local behavior layer only: it never starts an application transition. A host
/// callback effect is where the application seam (CPKG0023-0025) may be started by the host.
/// </remarks>
public sealed class BehaviorLifecycleUseCase : IUseCase, IDisposable
{
    private readonly List<BunitContext> contexts = [];

    /// <inheritdoc />
    public IReadOnlyList<ResultCase> ResultCases { get; private set; } = [];

    /// <summary>The captured lifecycle observations, one per criterion.</summary>
    public IReadOnlyList<LifecycleObservation> Observations { get; private set; } = [];

    /// <summary>The observation captured for one acceptance criterion.</summary>
    /// <param name="uac">The criterion identity.</param>
    public LifecycleObservation Observation(string uac) => Observations.Single(x => x.Uac == uac);

    /// <inheritdoc />
    public Task ArrangeAsync() => Task.CompletedTask;

    /// <inheritdoc />
    public async Task InvokeAsync()
    {
        Observations =
        [
            InitialRender(),
            Dispatch(),
            EffectRouting(),
            ControlledSync(),
            await DisposalCancelsAsync(),
            StaleCompletion(),
            RunnerFailure(),
        ];

        ResultCases = [.. Observations.Select(observation => new ResultCase(observation.Uac, observation))];
        await Task.Yield();
    }

    private static EventCallback<DisclosureState> Changed(List<bool> changes)
        => EventCallback.Factory.Create<DisclosureState>(changes, value => changes.Add(value.IsOpen));

    private BunitContext NewContext()
    {
        var context = new BunitContext { JSInterop = { Mode = JSRuntimeMode.Loose } };
        contexts.Add(context);
        return context;
    }

    private LifecycleObservation InitialRender()
    {
        var cut = NewContext().Render<DisclosureTestHost>();
        return Capture("01", cut, [], 0);
    }

    private LifecycleObservation Dispatch()
    {
        var changes = new List<bool>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.StateChanged, Changed(changes)));

        cut.Find("[data-slot='disclosure-trigger']").Click();

        return Capture("02", cut, [], changes.Count);
    }

    private LifecycleObservation EffectRouting()
    {
        var calls = new List<string>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.Effects, new DelegateEffectRunner((effect, _) =>
            {
                calls.Add(effect switch
                {
                    FocusEffect focus => $"focus:{focus.Target}",
                    AnnounceEffect announce => $"announce:{announce.Text}",
                    CallbackEffect callback => $"callback:{callback.Name}",
                    _ => effect.GetType().Name,
                });

                return Task.CompletedTask;
            })));

        cut.Find("[data-slot='disclosure-trigger']").Click();

        return Capture("03", cut, calls, 0);
    }

    private LifecycleObservation ControlledSync()
    {
        var changes = new List<bool>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.StateChanged, Changed(changes)));

        cut.Render(parameters => parameters.Add(host => host.State, new DisclosureState(IsOpen: true)));

        return Capture("04", cut, [], changes.Count);
    }

    private async Task<LifecycleObservation> DisposalCancelsAsync()
    {
        var gate = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        CancellationToken observed = default;

        var changes = new List<bool>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.StateChanged, Changed(changes))
            .Add(host => host.Effects, new DelegateEffectRunner(async (_, token) =>
            {
                observed = token;
                entered.TrySetResult();
                await gate.Task;
            })));

        var click = cut.Find("[data-slot='disclosure-trigger']").ClickAsync();
        await entered.Task;
        await cut.Instance.DisposeAsync();
        gate.SetResult();

        try
        {
            await click;
        }
        catch (OperationCanceledException)
        {
            // Expected: the dispatch observed the cancellation.
        }

        return new LifecycleObservation(
            "05",
            DataState(cut),
            cut.Instance.ReduceCalls,
            changes.Count,
            [],
            [],
            cut.Instance.LastEvent,
            TokenCancelled: observed.IsCancellationRequested);
    }

    private LifecycleObservation StaleCompletion()
    {
        var diagnostics = new List<string>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.OnDiagnostic, diagnostic => diagnostics.Add(diagnostic.Code)));

        cut.Find("[data-slot='disclosure-trigger']").Click();
        var current = cut.Instance.PendingCorrelation;
        cut.Instance.CompleteLate("dispatch-that-already-completed");

        return Capture("06", cut, [], 1, diagnostics, current);
    }

    private LifecycleObservation RunnerFailure()
    {
        var diagnostics = new List<string>();
        var cut = NewContext().Render<DisclosureTestHost>(parameters => parameters
            .Add(host => host.OnDiagnostic, diagnostic => diagnostics.Add(diagnostic.Code))
            .Add(host => host.Effects, new DelegateEffectRunner((effect, _) => effect is FocusEffect
                ? Task.FromException(new InvalidOperationException("focus runner failed"))
                : Task.CompletedTask)));

        cut.Find("[data-slot='disclosure-trigger']").Click();

        return Capture("07", cut, [], 1, diagnostics);
    }

    private static string? DataState(IRenderedComponent<DisclosureTestHost> cut)
        => cut.Find("[data-slot='disclosure']").GetAttribute("data-state");

    private static LifecycleObservation Capture(
        string uac,
        IRenderedComponent<DisclosureTestHost> cut,
        IReadOnlyList<string> runnerCalls,
        int changeCount,
        IReadOnlyList<string>? diagnostics = null,
        string? correlation = null)
        => new(
            uac,
            DataState(cut),
            cut.Instance.ReduceCalls,
            changeCount,
            runnerCalls,
            diagnostics ?? [],
            cut.Instance.LastEvent,
            Correlation: correlation);

    /// <inheritdoc />
    public void Dispose()
    {
        foreach (var context in contexts)
        {
            context.Dispose();
        }
    }

    /// <summary>An effect runner backed by a delegate, for probes that need custom behavior.</summary>
    private sealed class DelegateEffectRunner(Func<InteractionEffect, CancellationToken, Task> run)
        : IInteractionEffectRunner
    {
        public ValueTask RunAsync(InteractionEffect effect, CancellationToken cancellationToken = default)
            => new(run(effect, cancellationToken));
    }
}

/// <summary>One captured adapter-lifecycle observation.</summary>
/// <param name="Uac">The criterion identity.</param>
/// <param name="DataState">The rendered <c>data-state</c>.</param>
/// <param name="ReduceCalls">How many reductions ran.</param>
/// <param name="ChangeCount">How many <c>StateChanged</c> callbacks were raised.</param>
/// <param name="RunnerCalls">The effects the runner observed, in order.</param>
/// <param name="Diagnostics">The diagnostic codes the adapter reported.</param>
/// <param name="LastEvent">The last dispatched event name.</param>
/// <param name="TokenCancelled">Whether the effect token was cancelled by disposal.</param>
/// <param name="Correlation">The dispatch correlation id, when observed.</param>
public sealed record LifecycleObservation(
    string Uac,
    string? DataState,
    int ReduceCalls,
    int ChangeCount,
    IReadOnlyList<string> RunnerCalls,
    IReadOnlyList<string> Diagnostics,
    string? LastEvent,
    bool TokenCancelled = false,
    string? Correlation = null);




